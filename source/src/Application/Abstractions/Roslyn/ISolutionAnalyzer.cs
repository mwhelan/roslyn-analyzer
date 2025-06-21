using Microsoft.CodeAnalysis;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Application.Abstractions.Roslyn;

/// <summary>
/// Abstraction for extracting symbol information from Roslyn objects
/// </summary>
public interface ISolutionAnalyzer
{
    /// <summary>
    /// Analyze a complete solution and extract all symbols
    /// </summary>
    Task<AnalysisResult> AnalyzeSolutionAsync(Solution solution, CancellationToken cancellationToken = default);

    /// <summary>
    /// Analyze a single project and extract its symbols
    /// </summary>
    Task<AnalysisResult> AnalyzeProjectAsync(Project project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Analyze specific documents and extract their symbols
    /// </summary>
    Task<AnalysisResult> AnalyzeDocumentsAsync(IEnumerable<Document> documents, string projectId, CancellationToken cancellationToken = default);
}