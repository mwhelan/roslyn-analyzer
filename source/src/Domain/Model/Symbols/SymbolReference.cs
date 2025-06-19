using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Represents a location where a symbol is referenced in code
/// </summary>
public sealed class SymbolReference : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Foreign key to the symbol being referenced
    /// </summary>
    public Guid SymbolIndexId { get; set; }
    
    /// <summary>
    /// The file where the reference occurs
    /// </summary>
    public string FilePath { get; set; } = string.Empty;
    
    /// <summary>
    /// Line number of the reference
    /// </summary>
    public int Line { get; set; }
    
    /// <summary>
    /// Column number of the reference
    /// </summary>
    public int Column { get; set; }
    
    /// <summary>
    /// The kind of usage (Read, Write, Call, etc.)
    /// </summary>
    public ReferenceKind UsageKind { get; set; }
    
    /// <summary>
    /// The line of code containing the reference for quick preview
    /// </summary>
    public string CodeSnippet { get; set; } = string.Empty;
    
    /// <summary>
    /// Additional context lines stored as JSON for better understanding
    /// </summary>
    public string ContextJson { get; set; } = string.Empty;
    
    // Navigation property
    public SymbolIndex Symbol { get; set; } = null!;
}