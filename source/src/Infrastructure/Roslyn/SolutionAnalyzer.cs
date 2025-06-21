using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Single responsibility: Extract symbol information from Roslyn objects
/// </summary>
public sealed class SolutionAnalyzer : ISolutionAnalyzer
{
    private readonly ICompilationService _compilationService;
    private readonly ILogger<SolutionAnalyzer> _logger;

    public SolutionAnalyzer(ICompilationService compilationService, ILogger<SolutionAnalyzer> logger)
    {
        _compilationService = compilationService;
        _logger = logger;
    }

    /// <summary>
    /// Analyze a complete solution and extract all symbols
    /// </summary>
    public async Task<AnalysisResult> AnalyzeSolutionAsync(Solution solution, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Analyzing solution with {ProjectCount} projects", solution.Projects.Count());

        var analysisResult = new AnalysisResult();

        foreach (var project in solution.Projects)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var projectSymbols = await AnalyzeProjectAsync(project, cancellationToken);
            analysisResult.Merge(projectSymbols);
        }

        _logger.LogInformation("Solution analysis complete. Total symbols: {SymbolCount}", analysisResult.GetTotalSymbolCount());
        return analysisResult;
    }

    /// <summary>
    /// Analyze a single project and extract its symbols
    /// </summary>
    public async Task<AnalysisResult> AnalyzeProjectAsync(Project project, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Analyzing project: {ProjectName}", project.Name);

        var analysisResult = new AnalysisResult();
        var sharedSymbolLookup = new Dictionary<string, SymbolIndex>();

        // Two-pass analysis to handle ordering dependencies
        // Pass 1: Discover all symbols (classes, interfaces, methods, etc.)
        _logger.LogDebug("Pass 1: Discovering symbols in {DocumentCount} documents", project.Documents.Count());
        foreach (var document in project.Documents)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var documentSymbols = await AnalyzeDocumentSymbolsOnlyAsync(document, project.Id.ToString(), sharedSymbolLookup, cancellationToken);
            analysisResult.Merge(documentSymbols);
        }

        // Pass 2: Discover relationships (inheritance, method calls, etc.) now that all symbols are in the lookup
        _logger.LogDebug("Pass 2: Discovering relationships in {DocumentCount} documents", project.Documents.Count());
        foreach (var document in project.Documents)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var documentRelationships = await AnalyzeDocumentRelationshipsAsync(document, project.Id.ToString(), sharedSymbolLookup, cancellationToken);
            analysisResult.Merge(documentRelationships);
        }

        _logger.LogInformation("Project analysis complete: {ProjectName}. Symbols: {SymbolCount}",
            project.Name, analysisResult.GetTotalSymbolCount());

        return analysisResult;
    }

    /// <summary>
    /// Analyze specific documents and extract their symbols
    /// </summary>
    public async Task<AnalysisResult> AnalyzeDocumentsAsync(IEnumerable<Document> documents, string projectId, CancellationToken cancellationToken = default)
    {
        var documentList = documents.ToList(); // Materialize to avoid multiple enumerations
        _logger.LogInformation("Analyzing {DocumentCount} documents", documentList.Count);

        var analysisResult = new AnalysisResult();
        var sharedSymbolLookup = new Dictionary<string, SymbolIndex>();

        foreach (var document in documentList)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var documentSymbols = await AnalyzeDocumentAsync(document, projectId, sharedSymbolLookup, cancellationToken);
            analysisResult.Merge(documentSymbols);
        }

        _logger.LogInformation("Documents analysis complete. Symbols: {SymbolCount}", analysisResult.GetTotalSymbolCount());
        return analysisResult;
    }

    /// <summary>
    /// Pass 1: Analyze a document to discover symbols only (classes, interfaces, methods, etc.)
    /// </summary>
    private async Task<AnalysisResult> AnalyzeDocumentSymbolsOnlyAsync(
        Document document,
        string projectId,
        Dictionary<string, SymbolIndex> sharedSymbolLookup,
        CancellationToken cancellationToken)
    {
        var analysisResult = new AnalysisResult();

        try
        {
            if (document.FilePath == null)
            {
                _logger.LogWarning("Document has no file path, skipping");
                return analysisResult;
            }

            _logger.LogDebug("Analyzing document symbols: {DocumentPath}", document.FilePath);

            // Get the semantic model
            var semanticModel = await _compilationService.GetSemanticModelAsync(document, cancellationToken);
            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for {DocumentPath}", document.FilePath);
                return analysisResult;
            }

            // Get the syntax tree root
            var syntaxTree = semanticModel.SyntaxTree;
            var root = await syntaxTree.GetRootAsync(cancellationToken);

            // Create and run the walker for symbols only
            var walkerLogger = _logger as ILogger<SymbolIndexingWalker> ??
                              Microsoft.Extensions.Logging.Abstractions.NullLogger<SymbolIndexingWalker>.Instance;

            var walker = new SymbolIndexingWalker(
                semanticModel,
                projectId,
                document.FilePath,
                walkerLogger,
                sharedSymbolLookup,
                symbolsOnly: true); // Only discover symbols, skip relationships

            walker.Visit(root);

            // Only add symbols and references in pass 1
            analysisResult.AddSymbols(walker.DiscoveredSymbols);
            analysisResult.AddReferences(walker.DiscoveredReferences);

            return analysisResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing document symbols {DocumentPath}", document.FilePath ?? "unknown");
            return analysisResult;
        }
    }

    /// <summary>
    /// Pass 2: Analyze a document to discover relationships (inheritance, method calls, etc.)
    /// </summary>
    private async Task<AnalysisResult> AnalyzeDocumentRelationshipsAsync(
        Document document,
        string projectId,
        Dictionary<string, SymbolIndex> sharedSymbolLookup,
        CancellationToken cancellationToken)
    {
        var analysisResult = new AnalysisResult();

        try
        {
            if (document.FilePath == null)
            {
                _logger.LogWarning("Document has no file path, skipping");
                return analysisResult;
            }

            _logger.LogDebug("Analyzing document relationships: {DocumentPath}", document.FilePath);

            // Get the semantic model
            var semanticModel = await _compilationService.GetSemanticModelAsync(document, cancellationToken);
            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for {DocumentPath}", document.FilePath);
                return analysisResult;
            }

            // Get the syntax tree root
            var syntaxTree = semanticModel.SyntaxTree;
            var root = await syntaxTree.GetRootAsync(cancellationToken);

            // Create and run the walker for relationships only
            var walkerLogger = _logger as ILogger<SymbolIndexingWalker> ??
                              Microsoft.Extensions.Logging.Abstractions.NullLogger<SymbolIndexingWalker>.Instance;

            var walker = new SymbolIndexingWalker(
                semanticModel,
                projectId,
                document.FilePath,
                walkerLogger,
                sharedSymbolLookup,
                symbolsOnly: false); // Discover relationships, symbols are already in lookup

            walker.Visit(root);

            // Only add relationships in pass 2
            analysisResult.AddMethodCalls(walker.DiscoveredMethodCalls);
            analysisResult.AddTypeHierarchies(walker.DiscoveredTypeHierarchies);
            analysisResult.AddDependencies(walker.DiscoveredDependencies);

            return analysisResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing document relationships {DocumentPath}", document.FilePath ?? "unknown");
            return analysisResult;
        }
    }

    /// <summary>
    /// Analyze a single document and extract its symbols (legacy method for AnalyzeDocumentsAsync)
    /// </summary>
    private async Task<AnalysisResult> AnalyzeDocumentAsync(
        Document document,
        string projectId,
        Dictionary<string, SymbolIndex> sharedSymbolLookup,
        CancellationToken cancellationToken)
    {
        var analysisResult = new AnalysisResult();

        try
        {
            if (document.FilePath == null)
            {
                _logger.LogWarning("Document has no file path, skipping");
                return analysisResult;
            }

            _logger.LogDebug("Analyzing document: {DocumentPath}", document.FilePath);

            // Get the semantic model
            var semanticModel = await _compilationService.GetSemanticModelAsync(document, cancellationToken);
            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for {DocumentPath}", document.FilePath);
                return analysisResult;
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

            // Convert walker results to domain model
            analysisResult.AddSymbols(walker.DiscoveredSymbols);
            analysisResult.AddReferences(walker.DiscoveredReferences);
            analysisResult.AddMethodCalls(walker.DiscoveredMethodCalls);
            analysisResult.AddTypeHierarchies(walker.DiscoveredTypeHierarchies);
            analysisResult.AddDependencies(walker.DiscoveredDependencies);

            return analysisResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing document {DocumentPath}", document.FilePath ?? "unknown");
            return analysisResult;
        }
    }
}