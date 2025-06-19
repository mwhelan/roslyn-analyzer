using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Tracks the indexing progress and status for projects or solutions
/// </summary>
public sealed class IndexingState : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The project or solution being indexed
    /// </summary>
    public string ProjectId { get; set; } = string.Empty;
    
    /// <summary>
    /// Path to the solution file
    /// </summary>
    public string SolutionPath { get; set; } = string.Empty;
    
    /// <summary>
    /// Current status of the indexing process
    /// </summary>
    public IndexingStatus Status { get; set; }
    
    /// <summary>
    /// When the last full index was completed
    /// </summary>
    public DateTime? LastFullIndex { get; set; }
    
    /// <summary>
    /// When this indexing state was last updated
    /// </summary>
    public DateTime LastUpdated { get; set; }
    
    /// <summary>
    /// Total number of symbols indexed
    /// </summary>
    public int TotalSymbolsIndexed { get; set; }
    
    /// <summary>
    /// Number of errors encountered during indexing
    /// </summary>
    public int ErrorCount { get; set; }
    
    /// <summary>
    /// Details about any errors that occurred
    /// </summary>
    public string ErrorDetails { get; set; } = string.Empty;
    
    /// <summary>
    /// Progress percentage (0-100)
    /// </summary>
    public decimal ProgressPercentage { get; set; }
}