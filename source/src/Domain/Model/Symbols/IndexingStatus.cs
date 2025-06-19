namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents the status of symbol indexing for a project or solution
/// </summary>
public enum IndexingStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Error
}