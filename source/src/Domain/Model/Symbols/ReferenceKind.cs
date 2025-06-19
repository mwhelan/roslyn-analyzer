namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents the different ways a symbol can be referenced in code
/// </summary>
public enum ReferenceKind
{
    Declaration,
    Read,
    Write,
    Call,
    Implementation,
    Inheritance,
    TypeArgument,
    Return,
    Parameter
}