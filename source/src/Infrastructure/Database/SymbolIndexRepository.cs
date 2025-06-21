using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database;

/// <summary>
/// EF Core implementation of symbol index persistence
/// Single responsibility: Save and retrieve AnalysisResult using Entity Framework
/// </summary>
public sealed class SymbolIndexRepository : ISymbolIndexRepository
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ILogger<SymbolIndexRepository> _logger;

    public SymbolIndexRepository(IApplicationDbContext dbContext, ILogger<SymbolIndexRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SaveAsync(AnalysisResult analysisResult, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Saving analysis result with {SymbolCount} symbols, {ReferenceCount} references", 
            analysisResult.GetTotalSymbolCount(), analysisResult.GetTotalReferenceCount());

        // Validate before persistence
        var validation = analysisResult.Validate();
        if (!validation.IsValid)
        {
            var errors = string.Join(", ", validation.Errors);
            throw new InvalidOperationException($"Cannot save invalid analysis result: {errors}");
        }

        // Use a transaction for consistency
        var dbContext = (Microsoft.EntityFrameworkCore.DbContext)_dbContext;
        using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Insert symbols first (they are referenced by other entities)
            if (analysisResult.Symbols.Any())
            {
                _dbContext.SymbolIndexes.AddRange(analysisResult.Symbols);
            }

            // Insert references
            if (analysisResult.References.Any())
            {
                _dbContext.SymbolReferences.AddRange(analysisResult.References);
            }

            // Insert method call relations
            if (analysisResult.MethodCalls.Any())
            {
                _dbContext.MethodCallRelations.AddRange(analysisResult.MethodCalls);
            }

            // Insert type hierarchies
            if (analysisResult.TypeHierarchies.Any())
            {
                _dbContext.TypeHierarchies.AddRange(analysisResult.TypeHierarchies);
            }

            // Insert dependencies
            if (analysisResult.Dependencies.Any())
            {
                _dbContext.DependencyRelations.AddRange(analysisResult.Dependencies);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Successfully saved analysis result");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to save analysis result");
            
            // Log detailed information for debugging
            _logger.LogDebug("Analysis result details - Symbols: {SymbolCount}, References: {ReferenceCount}, MethodCalls: {MethodCallCount}",
                analysisResult.Symbols.Count, analysisResult.References.Count, analysisResult.MethodCalls.Count);
            
            throw new InvalidOperationException($"Failed to save analysis result: {ex.Message}", ex);
        }
    }

    public async Task<AnalysisResult?> GetByProjectAsync(string projectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading analysis result for project: {ProjectId}", projectId);

        var symbols = await _dbContext.SymbolIndexes
            .Where(s => s.ProjectId == projectId)
            .ToListAsync(cancellationToken);

        if (!symbols.Any())
        {
            _logger.LogDebug("No symbols found for project: {ProjectId}", projectId);
            return null;
        }

        var symbolIds = symbols.Select(s => s.Id).ToList();

        // Load related entities
        var references = await _dbContext.SymbolReferences
            .Where(r => symbolIds.Contains(r.SymbolIndexId))
            .ToListAsync(cancellationToken);

        var methodCalls = await _dbContext.MethodCallRelations
            .Where(m => symbolIds.Contains(m.CallerSymbolId) || symbolIds.Contains(m.CalleeSymbolId))
            .ToListAsync(cancellationToken);

        var typeHierarchies = await _dbContext.TypeHierarchies
            .Where(t => symbolIds.Contains(t.BaseSymbolId) || symbolIds.Contains(t.DerivedSymbolId))
            .ToListAsync(cancellationToken);

        var dependencies = await _dbContext.DependencyRelations
            .Where(d => symbolIds.Contains(d.FromSymbolId) || symbolIds.Contains(d.ToSymbolId))
            .ToListAsync(cancellationToken);

        // Build analysis result
        var analysisResult = new AnalysisResult();
        analysisResult.AddSymbols(symbols);
        analysisResult.AddReferences(references);
        analysisResult.AddMethodCalls(methodCalls);
        analysisResult.AddTypeHierarchies(typeHierarchies);
        analysisResult.AddDependencies(dependencies);

        _logger.LogDebug("Loaded analysis result for project {ProjectId}: {SymbolCount} symbols, {ReferenceCount} references",
            projectId, symbols.Count, references.Count);

        return analysisResult;
    }

    public async Task<AnalysisResult> GetByProjectsAsync(IEnumerable<string> projectIds, CancellationToken cancellationToken = default)
    {
        var projectIdList = projectIds.ToList();
        _logger.LogDebug("Loading analysis result for {ProjectCount} projects", projectIdList.Count);

        var analysisResult = new AnalysisResult();

        foreach (var projectId in projectIdList)
        {
            var projectResult = await GetByProjectAsync(projectId, cancellationToken);
            if (projectResult != null)
            {
                analysisResult.Merge(projectResult);
            }
        }

        return analysisResult;
    }

    public async Task<IEnumerable<SymbolReference>> FindReferencesAsync(string symbolName, SymbolKind? kind = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Finding references for symbol: {SymbolName}, kind: {Kind}", symbolName, kind);

        var query = _dbContext.SymbolReferences
            .Include(r => r.Symbol)
            .Where(r => r.Symbol.SymbolName == symbolName);

        if (kind.HasValue)
        {
            query = query.Where(r => r.Symbol.Kind == kind.Value);
        }

        var references = await query
            .OrderBy(r => r.FilePath)
            .ThenBy(r => r.Line)
            .ToListAsync(cancellationToken);

        _logger.LogDebug("Found {ReferenceCount} references for symbol: {SymbolName}", references.Count, symbolName);
        return references;
    }

    public async Task<IEnumerable<TypeHierarchy>> GetTypeHierarchyAsync(string typeName, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting type hierarchy for: {TypeName}", typeName);

        var hierarchies = await _dbContext.TypeHierarchies
            .Include(t => t.BaseSymbol)
            .Include(t => t.DerivedSymbol)
            .Where(t => t.BaseSymbol.SymbolName == typeName || t.DerivedSymbol.SymbolName == typeName)
            .ToListAsync(cancellationToken);

        _logger.LogDebug("Found {HierarchyCount} hierarchy relationships for type: {TypeName}", hierarchies.Count, typeName);
        return hierarchies;
    }

    public async Task<IEnumerable<MethodCallRelation>> GetCallGraphAsync(string methodName, string? className = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting call graph for method: {MethodName}, class: {ClassName}", methodName, className);

        var query = _dbContext.MethodCallRelations
            .Include(m => m.CallerSymbol)
            .Include(m => m.CalleeSymbol)
            .Where(m => m.CallerSymbol.SymbolName == methodName || m.CalleeSymbol.SymbolName == methodName);

        if (!string.IsNullOrWhiteSpace(className))
        {
            query = query.Where(m => 
                m.CallerSymbol.FullyQualifiedName.Contains(className) || 
                m.CalleeSymbol.FullyQualifiedName.Contains(className));
        }

        var callRelations = await query.ToListAsync(cancellationToken);

        _logger.LogDebug("Found {CallCount} call relationships for method: {MethodName}", callRelations.Count, methodName);
        return callRelations;
    }

    public async Task<IEnumerable<SymbolIndex>> GetSymbolsByKindAsync(SymbolKind kind, string? projectId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting symbols by kind: {Kind}, project: {ProjectId}", kind, projectId);

        var query = _dbContext.SymbolIndexes.Where(s => s.Kind == kind);

        if (!string.IsNullOrWhiteSpace(projectId))
        {
            query = query.Where(s => s.ProjectId == projectId);
        }

        var symbols = await query
            .OrderBy(s => s.FullyQualifiedName)
            .ToListAsync(cancellationToken);

        _logger.LogDebug("Found {SymbolCount} symbols of kind: {Kind}", symbols.Count, kind);
        return symbols;
    }

    public async Task<bool> ExistsAsync(string projectId, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.SymbolIndexes
            .AnyAsync(s => s.ProjectId == projectId, cancellationToken);

        _logger.LogDebug("Project {ProjectId} exists in index: {Exists}", projectId, exists);
        return exists;
    }

    public async Task DeleteByProjectAsync(string projectId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting all symbols for project: {ProjectId}", projectId);

        using var transaction = await ((Microsoft.EntityFrameworkCore.DbContext)_dbContext).Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Get all symbols for the project
            var symbolIds = await _dbContext.SymbolIndexes
                .Where(s => s.ProjectId == projectId)
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);

            if (!symbolIds.Any())
            {
                _logger.LogDebug("No symbols found to delete for project: {ProjectId}", projectId);
                return;
            }

            // Delete related entities first (foreign key constraints)
            await _dbContext.SymbolReferences
                .Where(r => symbolIds.Contains(r.SymbolIndexId))
                .ExecuteDeleteAsync(cancellationToken);

            await _dbContext.MethodCallRelations
                .Where(m => symbolIds.Contains(m.CallerSymbolId) || symbolIds.Contains(m.CalleeSymbolId))
                .ExecuteDeleteAsync(cancellationToken);

            await _dbContext.TypeHierarchies
                .Where(t => symbolIds.Contains(t.BaseSymbolId) || symbolIds.Contains(t.DerivedSymbolId))
                .ExecuteDeleteAsync(cancellationToken);

            await _dbContext.DependencyRelations
                .Where(d => symbolIds.Contains(d.FromSymbolId) || symbolIds.Contains(d.ToSymbolId))
                .ExecuteDeleteAsync(cancellationToken);

            // Delete symbols last
            await _dbContext.SymbolIndexes
                .Where(s => s.ProjectId == projectId)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Successfully deleted symbols for project: {ProjectId}", projectId);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to delete symbols for project: {ProjectId}", projectId);
            throw new InvalidOperationException($"Failed to delete symbols for project {projectId}", ex);
        }
    }

    public async Task<IndexingStatistics> GetStatisticsAsync(string? projectId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting indexing statistics for project: {ProjectId}", projectId ?? "all");

        var symbolQuery = _dbContext.SymbolIndexes.AsQueryable();
        var referenceQuery = _dbContext.SymbolReferences.AsQueryable();

        if (!string.IsNullOrWhiteSpace(projectId))
        {
            symbolQuery = symbolQuery.Where(s => s.ProjectId == projectId);
            
            var symbolIds = await symbolQuery.Select(s => s.Id).ToListAsync(cancellationToken);
            referenceQuery = referenceQuery.Where(r => symbolIds.Contains(r.SymbolIndexId));
        }

        var totalSymbols = await symbolQuery.CountAsync(cancellationToken);
        var totalReferences = await referenceQuery.CountAsync(cancellationToken);
        
        var symbolsByKind = await symbolQuery
            .GroupBy(s => s.Kind)
            .Select(g => new { Kind = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Kind, x => x.Count, cancellationToken);

        var lastIndexed = await _dbContext.IndexingStates
            .Where(s => projectId == null || s.ProjectId == projectId)
            .OrderByDescending(s => s.LastUpdated)
            .Select(s => s.LastUpdated)
            .FirstOrDefaultAsync(cancellationToken);

        return new IndexingStatistics
        {
            TotalSymbols = totalSymbols,
            TotalReferences = totalReferences,
            LastIndexed = lastIndexed,
            SymbolsByKind = symbolsByKind
        };
    }
}