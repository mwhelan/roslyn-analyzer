using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Roslyn;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Orchestrates the symbol indexing process using Roslyn APIs
/// </summary>
public sealed class SymbolIndexingService : ISymbolIndexingService
{
    private readonly IWorkspaceService _workspaceService;
    private readonly ICompilationService _compilationService;
    private readonly IApplicationDbContext _dbContext;
    private readonly ILogger<SymbolIndexingService> _logger;

    public SymbolIndexingService(
        IWorkspaceService workspaceService,
        ICompilationService compilationService,
        IApplicationDbContext dbContext,
        ILogger<SymbolIndexingService> logger)
    {
        _workspaceService = workspaceService;
        _compilationService = compilationService;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IndexingResult> InitializeIndexAsync(string solutionPath, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Starting symbol indexing for solution: {SolutionPath}", solutionPath);

            // Load the solution
            var solution = await _workspaceService.LoadSolutionAsync(solutionPath, cancellationToken);
            
            var totalSymbols = 0;
            var totalReferences = 0;
            var totalRelationships = 0;

            // Create initial indexing state
            var indexingState = new IndexingState
            {
                Id = Guid.NewGuid(),
                SolutionPath = solutionPath,
                ProjectId = "solution", // Could be more specific per project
                Status = IndexingStatus.InProgress,
                LastUpdated = DateTime.UtcNow,
                ProgressPercentage = 0,
                TotalSymbolsIndexed = 0,
                ErrorCount = 0,
                ErrorDetails = string.Empty
            };

            _dbContext.IndexingStates.Add(indexingState);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Process each project
            foreach (var project in solution.Projects)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                _logger.LogInformation("Processing project: {ProjectName}", project.Name);

                var projectResult = await IndexProjectAsync(project, indexingState, cancellationToken);
                totalSymbols += projectResult.SymbolsIndexed;
                totalReferences += projectResult.ReferencesIndexed;
                totalRelationships += projectResult.RelationshipsIndexed;
            }

            // Update final indexing state
            indexingState.Status = cancellationToken.IsCancellationRequested ? IndexingStatus.Failed : IndexingStatus.Completed;
            indexingState.LastFullIndex = DateTime.UtcNow;
            indexingState.ProgressPercentage = 100;
            indexingState.TotalSymbolsIndexed = totalSymbols;

            await _dbContext.SaveChangesAsync(cancellationToken);

            stopwatch.Stop();

            _logger.LogInformation("Indexing completed. Symbols: {Symbols}, References: {References}, Relationships: {Relationships}, Duration: {Duration}ms",
                totalSymbols, totalReferences, totalRelationships, stopwatch.ElapsedMilliseconds);

            return IndexingResult.CreateSuccess(stopwatch.Elapsed, totalSymbols, totalReferences, totalRelationships);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error during symbol indexing");
            
            return IndexingResult.CreateFailure(ex.Message, stopwatch.Elapsed);
        }
    }

    public async Task<IndexingResult> RefreshIndexAsync(IEnumerable<string> changedFiles, CancellationToken cancellationToken = default)
    {
        // For now, this is a simplified implementation
        // In a full implementation, this would only reprocess the changed files
        _logger.LogInformation("Refresh indexing not yet implemented for files: {Files}", 
            string.Join(", ", changedFiles));
        
        await Task.CompletedTask;
        return IndexingResult.CreateSuccess(TimeSpan.Zero, 0, 0, 0);
    }

    public async Task<bool> IsIndexCurrentAsync(string projectId, CancellationToken cancellationToken = default)
    {
        var indexingState = await _dbContext.IndexingStates
            .Where(state => state.ProjectId == projectId)
            .OrderByDescending(state => state.LastUpdated)
            .FirstOrDefaultAsync(cancellationToken);

        if (indexingState == null)
        {
            return false;
        }

        return indexingState.Status == IndexingStatus.Completed;
    }

    private async Task<IndexingResult> IndexProjectAsync(
        Microsoft.CodeAnalysis.Project project, 
        IndexingState indexingState,
        CancellationToken cancellationToken)
    {
        var symbolsIndexed = 0;
        var referencesIndexed = 0;
        var relationshipsIndexed = 0;

        try
        {
            // Get all documents in the project
            var documents = await _workspaceService.GetDocumentsAsync(project.Id, cancellationToken);

            // Collect all symbols and relationships from all documents first
            var aggregatedSymbols = new List<SymbolIndex>();
            var aggregatedReferences = new List<SymbolReference>();
            var aggregatedMethodCalls = new List<MethodCallRelation>();
            var aggregatedTypeHierarchies = new List<TypeHierarchy>();
            var aggregatedDependencies = new List<DependencyRelation>();
            
            // Shared symbol lookup across all documents in the project
            var sharedSymbolLookup = new Dictionary<string, SymbolIndex>();

            // Process all documents and collect entities
            foreach (var document in documents)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var walker = await CreateWalkerForDocumentAsync(document, project.Id.ToString(), sharedSymbolLookup, cancellationToken);
                if (walker != null)
                {
                    aggregatedSymbols.AddRange(walker.DiscoveredSymbols);
                    aggregatedReferences.AddRange(walker.DiscoveredReferences);
                    aggregatedMethodCalls.AddRange(walker.DiscoveredMethodCalls);
                    aggregatedTypeHierarchies.AddRange(walker.DiscoveredTypeHierarchies);
                    aggregatedDependencies.AddRange(walker.DiscoveredDependencies);
                }
            }

            // Batch insert all collected entities
            await BatchInsertAllEntitiesAsync(
                aggregatedSymbols,
                aggregatedReferences,
                aggregatedMethodCalls,
                aggregatedTypeHierarchies,
                aggregatedDependencies,
                cancellationToken);

            symbolsIndexed = aggregatedSymbols.Count;
            referencesIndexed = aggregatedReferences.Count;
            relationshipsIndexed = aggregatedMethodCalls.Count + aggregatedTypeHierarchies.Count + aggregatedDependencies.Count;

            return IndexingResult.CreateSuccess(TimeSpan.Zero, symbolsIndexed, referencesIndexed, relationshipsIndexed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error indexing project {ProjectName}", project.Name);
            indexingState.ErrorCount++;
            indexingState.ErrorDetails = $"Project {project.Name}: {ex.Message}";
            
            return IndexingResult.CreateFailure(ex.Message, TimeSpan.Zero);
        }
    }

    private async Task<SymbolIndexingWalker?> CreateWalkerForDocumentAsync(
        Microsoft.CodeAnalysis.Document document, 
        string projectId,
        Dictionary<string, SymbolIndex> sharedSymbolLookup,
        CancellationToken cancellationToken)
    {
        try
        {
            if (document.FilePath == null)
            {
                return null;
            }

            _logger.LogDebug("Processing document: {DocumentPath}", document.FilePath);

            // Get the semantic model
            var semanticModel = await _compilationService.GetSemanticModelAsync(document, cancellationToken);
            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for {DocumentPath}", document.FilePath);
                return null;
            }

            // Get the syntax tree root
            var syntaxTree = semanticModel.SyntaxTree;
            var root = await syntaxTree.GetRootAsync(cancellationToken);

            // Create and run the walker
            var walkerLogger = _logger as ILogger<SymbolIndexingWalker> ?? 
                              Microsoft.Extensions.Logging.Abstractions.NullLogger<SymbolIndexingWalker>.Instance;
            
            var walker = new SymbolIndexingWalker(
                semanticModel, 
                projectId, 
                document.FilePath,
                walkerLogger,
                sharedSymbolLookup);

            walker.Visit(root);

            return walker;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing document {DocumentPath}", document.FilePath ?? "unknown");
            return null;
        }
    }

    private async Task BatchInsertAllEntitiesAsync(
        List<SymbolIndex> symbols,
        List<SymbolReference> references,
        List<MethodCallRelation> methodCalls,
        List<TypeHierarchy> typeHierarchies,
        List<DependencyRelation> dependencies,
        CancellationToken cancellationToken)
    {
        // Use a transaction for consistency
        var dbContext = (Microsoft.EntityFrameworkCore.DbContext)_dbContext;
        using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Insert symbols
            if (symbols.Any())
            {
                _dbContext.SymbolIndexes.AddRange(symbols);
            }

            // Insert references
            if (references.Any())
            {
                _dbContext.SymbolReferences.AddRange(references);
            }

            // Insert method call relations
            if (methodCalls.Any())
            {
                _dbContext.MethodCallRelations.AddRange(methodCalls);
            }

            // Insert type hierarchies
            if (typeHierarchies.Any())
            {
                _dbContext.TypeHierarchies.AddRange(typeHierarchies);
            }

            // Insert dependencies
            if (dependencies.Any())
            {
                _dbContext.DependencyRelations.AddRange(dependencies);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogDebug("Inserted {Symbols} symbols, {References} references, {Calls} method calls, {Types} type hierarchies",
                symbols.Count,
                references.Count,
                methodCalls.Count,
                typeHierarchies.Count);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to insert symbols in batch. Symbols: {SymbolCount}, References: {ReferenceCount}, MethodCalls: {MethodCallCount}, TypeHierarchies: {TypeHierarchyCount}",
                symbols.Count,
                references.Count,
                methodCalls.Count,
                typeHierarchies.Count);
            
            // Log detailed entity information for debugging
            _logger.LogDebug("Sample symbols: {@Symbols}", symbols.Take(3));
            _logger.LogDebug("Sample references: {@References}", references.Take(3));
            
            // Log inner exception details
            var innerException = ex;
            while (innerException != null)
            {
                _logger.LogError("Exception: {ExceptionType}: {Message}", innerException.GetType().Name, innerException.Message);
                innerException = innerException.InnerException;
            }
            
            throw new InvalidOperationException($"Symbol indexing failed during batch insert: {ex.Message}", ex);
        }
    }
}