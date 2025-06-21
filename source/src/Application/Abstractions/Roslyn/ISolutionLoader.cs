using Microsoft.CodeAnalysis;

namespace RoslynAnalyzer.Application.Abstractions.Roslyn;

/// <summary>
/// Abstraction for loading Roslyn Solution, Project, and Document objects
/// </summary>
public interface ISolutionLoader
{
    /// <summary>
    /// Load a complete solution from file path
    /// </summary>
    Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Load a single project by ID from the solution
    /// </summary>
    Task<Project?> LoadProjectAsync(Solution solution, ProjectId projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Load specific documents from a project
    /// </summary>
    Task<IEnumerable<Document>> LoadDocumentsAsync(Project project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Load specific documents by file paths
    /// </summary>
    Task<IEnumerable<Document>> LoadDocumentsAsync(Solution solution, IEnumerable<string> filePaths, CancellationToken cancellationToken = default);
}