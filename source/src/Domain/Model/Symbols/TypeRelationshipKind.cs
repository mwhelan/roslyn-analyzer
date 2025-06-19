namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents the different types of relationships between symbols in type hierarchies
/// </summary>
public enum TypeRelationshipKind
{
    BaseClass,
    DerivedClass,
    Interface,
    Implementation
}