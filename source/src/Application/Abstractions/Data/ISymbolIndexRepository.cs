using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Application.Abstractions.Data;

/// <summary>
/// Single responsibility: Persistence abstraction for symbol analysis results
/// </summary>
public interface ISymbolIndexRepository
{
    /// <summary>
    /// Save complete analysis result to persistent storage
    /// </summary>
    Task SaveAsync(AnalysisResult analysisResult, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get analysis result by project ID
    /// </summary>
    Task<AnalysisResult?> GetByProjectAsync(string projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get analysis result for multiple projects
    /// </summary>
    Task<AnalysisResult> GetByProjectsAsync(IEnumerable<string> projectIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Find all references to a specific symbol
    /// </summary>
    Task<IEnumerable<SymbolReference>> FindReferencesAsync(string symbolName, SymbolKind? kind = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get type hierarchy for a specific type
    /// </summary>
    Task<IEnumerable<TypeHierarchy>> GetTypeHierarchyAsync(string typeName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get method call graph for a specific method
    /// </summary>
    Task<IEnumerable<MethodCallRelation>> GetCallGraphAsync(string methodName, string? className = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get symbols by kind (classes, methods, properties, etc.)
    /// </summary>
    Task<IEnumerable<SymbolIndex>> GetSymbolsByKindAsync(SymbolKind kind, string? projectId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if symbols exist for a project
    /// </summary>
    Task<bool> ExistsAsync(string projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete all symbols for a project (for re-indexing)
    /// </summary>
    Task DeleteByProjectAsync(string projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get indexing statistics
    /// </summary>
    Task<IndexingStatistics> GetStatisticsAsync(string? projectId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics about indexed symbols
/// </summary>
public class IndexingStatistics
{
    public int TotalSymbols { get; set; }
    public int TotalReferences { get; set; }
    public int TotalMethodCalls { get; set; }
    public int TotalTypeHierarchies { get; set; }
    public int TotalDependencies { get; set; }
    public DateTime? LastIndexed { get; set; }
    public IReadOnlyDictionary<SymbolKind, int> SymbolsByKind { get; set; } = new Dictionary<SymbolKind, int>();
}