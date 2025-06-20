using Microsoft.CodeAnalysis;

namespace RoslynAnalyzer.Application.Abstractions.Roslyn;

/// <summary>
/// Service for getting compilation and semantic model information
/// </summary>
public interface ICompilationService
{
    /// <summary>
    /// Gets the compilation for a project
    /// </summary>
    Task<Compilation?> GetCompilationAsync(Project project, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets the semantic model for a document
    /// </summary>
    Task<SemanticModel?> GetSemanticModelAsync(Document document, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets all syntax trees in a compilation
    /// </summary>
    Task<IEnumerable<SyntaxTree>> GetSyntaxTreesAsync(Project project, CancellationToken cancellationToken = default);
}