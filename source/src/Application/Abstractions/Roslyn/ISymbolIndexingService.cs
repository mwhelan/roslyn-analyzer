using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Application.Abstractions.Roslyn;

/// <summary>
/// High-level service for indexing symbol information from C# solutions
/// </summary>
public interface ISymbolIndexingService
{
    /// <summary>
    /// Initializes the symbol index for a solution
    /// </summary>
    Task<IndexingResult> InitializeIndexAsync(string solutionPath, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Refreshes the index for specific files
    /// </summary>
    Task<IndexingResult> RefreshIndexAsync(IEnumerable<string> changedFiles, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Checks if the index is current for a project
    /// </summary>
    Task<bool> IsIndexCurrentAsync(string projectId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of an indexing operation
/// </summary>
public class IndexingResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan Duration { get; set; }
    public int SymbolsIndexed { get; set; }
    public int ReferencesIndexed { get; set; }
    public int RelationshipsIndexed { get; set; }
    
    public static IndexingResult CreateSuccess(TimeSpan duration, int symbols, int references, int relationships)
    {
        return new IndexingResult
        {
            Success = true,
            Duration = duration,
            SymbolsIndexed = symbols,
            ReferencesIndexed = references,
            RelationshipsIndexed = relationships
        };
    }
    
    public static IndexingResult CreateFailure(string errorMessage, TimeSpan duration)
    {
        return new IndexingResult
        {
            Success = false,
            ErrorMessage = errorMessage,
            Duration = duration
        };
    }
}