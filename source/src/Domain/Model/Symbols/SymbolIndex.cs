using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Primary aggregate root for indexed symbols (classes, methods, properties, etc.)
/// Represents a symbol declaration with its metadata and relationships
/// </summary>
public sealed class SymbolIndex : Entity
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The symbol name without namespace (e.g., "UserService")
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;
    
    /// <summary>
    /// Fully qualified name including namespace (e.g., "MyApp.Services.UserService")
    /// </summary>
    public string FullyQualifiedName { get; set; } = string.Empty;
    
    /// <summary>
    /// The kind of symbol (Class, Method, Property, etc.)
    /// </summary>
    public SymbolKind Kind { get; set; }
    
    /// <summary>
    /// The project this symbol belongs to
    /// </summary>
    public string ProjectId { get; set; } = string.Empty;
    
    /// <summary>
    /// The file where this symbol is declared
    /// </summary>
    public string DeclarationFile { get; set; } = string.Empty;
    
    /// <summary>
    /// Line number of the symbol declaration
    /// </summary>
    public int DeclarationLine { get; set; }
    
    /// <summary>
    /// Column number of the symbol declaration
    /// </summary>
    public int DeclarationColumn { get; set; }
    
    /// <summary>
    /// Timestamp when this symbol was last indexed
    /// </summary>
    public DateTime LastIndexed { get; set; }
    
    /// <summary>
    /// Hash of the file content to detect changes
    /// </summary>
    public string FileContentHash { get; set; } = string.Empty;
    
    // Navigation properties for relationships
    public ICollection<SymbolReference> References { get; set; } = new List<SymbolReference>();
    public ICollection<MethodCallRelation> CalledByMethods { get; set; } = new List<MethodCallRelation>();
    public ICollection<MethodCallRelation> CallsToMethods { get; set; } = new List<MethodCallRelation>();
    public ICollection<TypeHierarchy> BaseTypes { get; set; } = new List<TypeHierarchy>();
    public ICollection<TypeHierarchy> DerivedTypes { get; set; } = new List<TypeHierarchy>();
    public ICollection<DependencyRelation> DependsOn { get; set; } = new List<DependencyRelation>();
    public ICollection<DependencyRelation> DependedOnBy { get; set; } = new List<DependencyRelation>();
}