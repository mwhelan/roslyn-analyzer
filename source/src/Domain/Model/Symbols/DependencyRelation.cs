using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents dependencies between symbols for dependency analysis
/// </summary>
public sealed class DependencyRelation : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The symbol ID that has the dependency
    /// </summary>
    public Guid FromSymbolId { get; set; }
    
    /// <summary>
    /// The symbol ID that is being depended upon
    /// </summary>
    public Guid ToSymbolId { get; set; }
    
    /// <summary>
    /// The type of dependency (Uses, Inherits, Implements, etc.)
    /// </summary>
    public string DependencyType { get; set; } = string.Empty;
    
    /// <summary>
    /// Number of times this dependency is used
    /// </summary>
    public int UsageCount { get; set; }
    
    /// <summary>
    /// When this dependency was first detected
    /// </summary>
    public DateTime FirstSeenAt { get; set; }
    
    /// <summary>
    /// When this dependency was last seen
    /// </summary>
    public DateTime LastSeenAt { get; set; }
    
    // Navigation properties
    public SymbolIndex FromSymbol { get; set; } = null!;
    public SymbolIndex ToSymbol { get; set; } = null!;
}