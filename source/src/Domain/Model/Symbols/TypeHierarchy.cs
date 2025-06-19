using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents inheritance and interface implementation relationships between types
/// </summary>
public sealed class TypeHierarchy : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The symbol ID of the base type or interface
    /// </summary>
    public Guid BaseSymbolId { get; set; }
    
    /// <summary>
    /// The symbol ID of the derived type or implementing class
    /// </summary>
    public Guid DerivedSymbolId { get; set; }
    
    /// <summary>
    /// The type of relationship (BaseClass, Interface, Implementation, etc.)
    /// </summary>
    public TypeRelationshipKind RelationshipKind { get; set; }
    
    /// <summary>
    /// Indicates if this is a direct relationship (not through intermediary types)
    /// </summary>
    public bool IsDirect { get; set; }
    
    /// <summary>
    /// The inheritance depth (0 for direct, 1+ for indirect)
    /// </summary>
    public int Depth { get; set; }
    
    // Navigation properties
    public SymbolIndex BaseSymbol { get; set; } = null!;
    public SymbolIndex DerivedSymbol { get; set; } = null!;
}