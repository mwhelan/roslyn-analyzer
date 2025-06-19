using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents a caller-callee relationship between methods for call graph analysis
/// </summary>
public sealed class MethodCallRelation : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The symbol ID of the method making the call
    /// </summary>
    public Guid CallerSymbolId { get; set; }
    
    /// <summary>
    /// The symbol ID of the method being called
    /// </summary>
    public Guid CalleeSymbolId { get; set; }
    
    /// <summary>
    /// The file where the call occurs
    /// </summary>
    public string FilePath { get; set; } = string.Empty;
    
    /// <summary>
    /// Line number of the method call
    /// </summary>
    public int Line { get; set; }
    
    /// <summary>
    /// Column number of the method call
    /// </summary>
    public int Column { get; set; }
    
    /// <summary>
    /// Indicates if this is a direct call or through interface/virtual dispatch
    /// </summary>
    public bool IsDirectCall { get; set; }
    
    /// <summary>
    /// For async calls, indicates if the call is properly awaited
    /// </summary>
    public bool? IsAwaited { get; set; }
    
    /// <summary>
    /// The type of call (Direct, Virtual, Interface, etc.)
    /// </summary>
    public CallType CallType { get; set; }
    
    // Navigation properties
    public SymbolIndex CallerSymbol { get; set; } = null!;
    public SymbolIndex CalleeSymbol { get; set; } = null!;
}