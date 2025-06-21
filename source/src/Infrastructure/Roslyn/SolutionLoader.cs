using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Single responsibility: Load Roslyn Solution, Project, and Document objects
/// </summary>
public sealed class SolutionLoader : ISolutionLoader
{
    private readonly IWorkspaceService _workspaceService;
    private readonly ILogger<SolutionLoader> _logger;

    public SolutionLoader(IWorkspaceService workspaceService, ILogger<SolutionLoader> logger)
    {
        _workspaceService = workspaceService;
        _logger = logger;
    }

    /// <summary>
    /// Load a complete solution from file path
    /// </summary>
    public async Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Loading solution: {SolutionPath}", solutionPath);
        
        var solution = await _workspaceService.LoadSolutionAsync(solutionPath, cancellationToken);
        
        _logger.LogInformation("Loaded solution with {ProjectCount} projects", solution.Projects.Count());
        return solution;
    }

    /// <summary>
    /// Load a single project by ID from the solution
    /// </summary>
    public Task<Project?> LoadProjectAsync(Solution solution, ProjectId projectId, CancellationToken cancellationToken = default)
    {
        var project = solution.GetProject(projectId);
        if (project == null)
        {
            _logger.LogWarning("Project not found: {ProjectId}", projectId);
            return Task.FromResult<Project?>(null);
        }

        _logger.LogDebug("Loaded project: {ProjectName}", project.Name);
        return Task.FromResult<Project?>(project);
    }

    /// <summary>
    /// Load specific documents from a project
    /// </summary>
    public async Task<IEnumerable<Document>> LoadDocumentsAsync(Project project, CancellationToken cancellationToken = default)
    {
        var documents = await _workspaceService.GetDocumentsAsync(project.Id, cancellationToken);
        
        _logger.LogDebug("Loaded {DocumentCount} documents from project {ProjectName}", 
            documents.Count(), project.Name);
        
        return documents;
    }

    /// <summary>
    /// Load specific documents by file paths
    /// </summary>
    public Task<IEnumerable<Document>> LoadDocumentsAsync(Solution solution, IEnumerable<string> filePaths, CancellationToken cancellationToken = default)
    {
        var filePathList = filePaths.ToList(); // Materialize to avoid multiple enumerations
        var documents = new List<Document>();
        
        foreach (var filePath in filePathList)
        {
            var document = solution.Projects
                .SelectMany(p => p.Documents)
                .FirstOrDefault(d => string.Equals(d.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
                
            if (document != null)
            {
                documents.Add(document);
                _logger.LogDebug("Found document: {FilePath}", filePath);
            }
            else
            {
                _logger.LogWarning("Document not found: {FilePath}", filePath);
            }
        }

        _logger.LogInformation("Loaded {DocumentCount} documents from {RequestedCount} file paths", 
            documents.Count, filePathList.Count);
        
        return Task.FromResult<IEnumerable<Document>>(documents);
    }
}