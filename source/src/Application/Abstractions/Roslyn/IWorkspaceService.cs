using Microsoft.CodeAnalysis;

namespace RoslynAnalyzer.Application.Abstractions.Roslyn;

/// <summary>
/// Abstraction over Roslyn workspace operations.
/// This interface belongs to the application but is implemented in Infrastructure.
/// </summary>
public interface IWorkspaceService
{
    /// <summary>
    /// Loads a solution from disk into memory
    /// </summary>
    Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets a specific project by ID
    /// </summary>
    Task<Project?> GetProjectAsync(ProjectId projectId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets all documents in a project for processing
    /// </summary>
    Task<IEnumerable<Document>> GetDocumentsAsync(ProjectId projectId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Closes and disposes workspace resources
    /// </summary>
    Task DisposeWorkspaceAsync();
}