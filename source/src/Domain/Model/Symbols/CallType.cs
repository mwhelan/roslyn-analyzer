namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents the different types of method calls in the call graph
/// </summary>
public enum CallType
{
    Direct,
    Virtual,
    Interface,
    Abstract,
    Async,
    Static
}