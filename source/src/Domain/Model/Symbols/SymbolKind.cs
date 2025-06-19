namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents the different kinds of symbols that can be indexed and analyzed
/// </summary>
public enum SymbolKind
{
    Class,
    Interface,
    Struct,
    Enum,
    Method,
    Property,
    Field,
    Event,
    Delegate,
    Namespace
}