namespace RoslynAnalyzer.Domain.Model.Symbols;

/// <summary>
/// Domain aggregate representing the complete result of symbol analysis
/// Encapsulates business rules for symbol indexing and provides a cohesive API
/// </summary>
public sealed class AnalysisResult
{
    private readonly List<SymbolIndex> _symbols = new();
    private readonly List<SymbolReference> _references = new();
    private readonly List<MethodCallRelation> _methodCalls = new();
    private readonly List<TypeHierarchy> _typeHierarchies = new();
    private readonly List<DependencyRelation> _dependencies = new();

    /// <summary>
    /// All discovered symbols (classes, methods, properties, etc.)
    /// </summary>
    public IReadOnlyList<SymbolIndex> Symbols => _symbols.AsReadOnly();

    /// <summary>
    /// All discovered symbol references (usages)
    /// </summary>
    public IReadOnlyList<SymbolReference> References => _references.AsReadOnly();

    /// <summary>
    /// All discovered method call relationships
    /// </summary>
    public IReadOnlyList<MethodCallRelation> MethodCalls => _methodCalls.AsReadOnly();

    /// <summary>
    /// All discovered type hierarchy relationships (inheritance, interfaces)
    /// </summary>
    public IReadOnlyList<TypeHierarchy> TypeHierarchies => _typeHierarchies.AsReadOnly();

    /// <summary>
    /// All discovered dependency relationships
    /// </summary>
    public IReadOnlyList<DependencyRelation> Dependencies => _dependencies.AsReadOnly();

    /// <summary>
    /// Business rule: Add symbols with validation
    /// </summary>
    public void AddSymbols(IEnumerable<SymbolIndex> symbols)
    {
        foreach (var symbol in symbols)
        {
            AddSymbol(symbol);
        }
    }

    /// <summary>
    /// Business rule: Add a single symbol with validation
    /// </summary>
    public void AddSymbol(SymbolIndex symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);

        if (string.IsNullOrWhiteSpace(symbol.SymbolName))
        {
            throw new ArgumentException("Symbol must have a name", nameof(symbol));
        }

        if (string.IsNullOrWhiteSpace(symbol.FullyQualifiedName))
        {
            throw new ArgumentException("Symbol must have a fully qualified name", nameof(symbol));
        }

        // Business rule: Prevent duplicate symbols by fully qualified name and project
        var existingSymbol = _symbols.FirstOrDefault(s =>
            s.FullyQualifiedName == symbol.FullyQualifiedName &&
            s.ProjectId == symbol.ProjectId &&
            s.Kind == symbol.Kind);

        if (existingSymbol == null)
        {
            _symbols.Add(symbol);
        }
        // If duplicate exists, we could merge or log - for now just skip
    }

    /// <summary>
    /// Add symbol references with validation
    /// </summary>
    public void AddReferences(IEnumerable<SymbolReference> references)
    {
        foreach (var reference in references)
        {
            AddReference(reference);
        }
    }

    /// <summary>
    /// Add a single reference with validation
    /// </summary>
    public void AddReference(SymbolReference reference)
    {
        ArgumentNullException.ThrowIfNull(reference);

        if (string.IsNullOrWhiteSpace(reference.FilePath))
        {
            throw new ArgumentException("Reference must have a file path", nameof(reference));
        }

        _references.Add(reference);
    }

    /// <summary>
    /// Add method call relationships
    /// </summary>
    public void AddMethodCalls(IEnumerable<MethodCallRelation> methodCalls)
    {
        _methodCalls.AddRange(methodCalls ?? Enumerable.Empty<MethodCallRelation>());
    }

    /// <summary>
    /// Add type hierarchy relationships
    /// </summary>
    public void AddTypeHierarchies(IEnumerable<TypeHierarchy> typeHierarchies)
    {
        _typeHierarchies.AddRange(typeHierarchies ?? Enumerable.Empty<TypeHierarchy>());
    }

    /// <summary>
    /// Add dependency relationships
    /// </summary>
    public void AddDependencies(IEnumerable<DependencyRelation> dependencies)
    {
        _dependencies.AddRange(dependencies ?? Enumerable.Empty<DependencyRelation>());
    }

    /// <summary>
    /// Merge another analysis result into this one
    /// </summary>
    public void Merge(AnalysisResult other)
    {
        if (other == null)
        {
            return;
        }

        AddSymbols(other.Symbols);
        AddReferences(other.References);
        AddMethodCalls(other.MethodCalls);
        AddTypeHierarchies(other.TypeHierarchies);
        AddDependencies(other.Dependencies);
    }

    /// <summary>
    /// Get total count of all symbols
    /// </summary>
    public int GetTotalSymbolCount() => _symbols.Count;

    /// <summary>
    /// Get total count of all references
    /// </summary>
    public int GetTotalReferenceCount() => _references.Count;

    /// <summary>
    /// Get total count of all relationships
    /// </summary>
    public int GetTotalRelationshipCount() => _methodCalls.Count + _typeHierarchies.Count + _dependencies.Count;

    /// <summary>
    /// Business rule: Validate the analysis result is complete and consistent
    /// </summary>
    public bool IsValid()
    {
        // Business rules for a valid analysis result
        if (!_symbols.Any())
        {
            return false; // Must have at least one symbol
        }

        // All references must point to existing symbols
        var symbolIds = _symbols.Select(s => s.Id).ToHashSet();
        var invalidReferences = _references.Where(r => !symbolIds.Contains(r.SymbolIndexId));

        if (invalidReferences.Any())
        {
            return false; // References must point to valid symbols
        }

        return true;
    }

    /// <summary>
    /// Get symbols by kind (classes, methods, properties, etc.)
    /// </summary>
    public IEnumerable<SymbolIndex> GetSymbolsByKind(SymbolKind kind)
    {
        return _symbols.Where(s => s.Kind == kind);
    }

    /// <summary>
    /// Get symbols by project
    /// </summary>
    public IEnumerable<SymbolIndex> GetSymbolsByProject(string projectId)
    {
        return _symbols.Where(s => s.ProjectId == projectId);
    }

    /// <summary>
    /// Business rule: Check if analysis contains any errors that would prevent persistence
    /// </summary>
    public ValidationResult Validate()
    {
        var errors = new List<string>();

        if (!_symbols.Any())
        {
            errors.Add("Analysis result must contain at least one symbol");
        }

        // Check for orphaned references
        var symbolIds = _symbols.Select(s => s.Id).ToHashSet();
        var orphanedReferences = _references.Where(r => !symbolIds.Contains(r.SymbolIndexId)).ToList();

        if (orphanedReferences.Any())
        {
            errors.Add($"Found {orphanedReferences.Count} references pointing to non-existent symbols");
        }

        // Check for invalid method call relationships
        var invalidMethodCalls = _methodCalls.Where(mc =>
            !symbolIds.Contains(mc.CallerSymbolId) ||
            !symbolIds.Contains(mc.CalleeSymbolId)).ToList();

        if (invalidMethodCalls.Any())
        {
            errors.Add($"Found {invalidMethodCalls.Count} method calls with invalid symbol references");
        }

        return errors.Any()
            ? ValidationResult.Failure(errors)
            : ValidationResult.Success();
    }
}

/// <summary>
/// Result of validation with detailed error information
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; private set; }
    public IReadOnlyList<string> Errors { get; private set; } = new List<string>();

    private ValidationResult(bool isValid, IEnumerable<string>? errors = null)
    {
        IsValid = isValid;
        Errors = errors?.ToList().AsReadOnly() ?? new List<string>().AsReadOnly();
    }

    public static ValidationResult Success() => new(true);
    public static ValidationResult Failure(IEnumerable<string> errors) => new(false, errors);
}