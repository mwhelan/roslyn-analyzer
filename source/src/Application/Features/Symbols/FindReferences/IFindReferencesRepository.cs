using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Application.Features.Symbols.FindReferences;

/// <summary>
/// Repository for finding symbol references with specific filtering and projection capabilities.
/// Each method represents a genuine use case from the FindReferences handler.
/// </summary>
public interface IFindReferencesRepository
{
    /// <summary>
    /// Finds all references to a symbol with optional kind and project scope filtering.
    /// Returns the complete object graph needed for the response.
    /// </summary>
    Task<IEnumerable<SymbolReference>> FindReferencesAsync(
        string symbolName, 
        SymbolKind? symbolKind = null, 
        string? projectScope = null, 
        CancellationToken cancellationToken = default);
}