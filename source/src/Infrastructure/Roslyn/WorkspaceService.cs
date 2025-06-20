using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Concrete implementation using MSBuildWorkspace
/// </summary>
public sealed class WorkspaceService : IWorkspaceService, IDisposable
{
    private readonly ILogger<WorkspaceService> _logger;
    private MSBuildWorkspace? _workspace;
    private Solution? _currentSolution;
    private static readonly object _lock = new();
    private static bool _msbuildRegistered;

    public WorkspaceService(ILogger<WorkspaceService> logger)
    {
        _logger = logger;
        EnsureMSBuildRegistered();
    }

    public async Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException($"Solution file not found: {solutionPath}");
        }

        _logger.LogInformation("Loading solution from {SolutionPath}", solutionPath);

        try
        {
            // Dispose existing workspace if any
            await DisposeWorkspaceAsync();

            // Create new workspace
            _workspace = MSBuildWorkspace.Create();

            // Register diagnostic handler for build issues
            _workspace.WorkspaceFailed += OnWorkspaceFailed;

            // Load the solution
            _currentSolution = await _workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

            _logger.LogInformation("Successfully loaded solution with {ProjectCount} projects", 
                _currentSolution.Projects.Count());

            return _currentSolution;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load solution from {SolutionPath}", solutionPath);
            throw new InvalidOperationException($"Unable to load solution from {solutionPath}", ex);
        }
    }

    public async Task<Project?> GetProjectAsync(ProjectId projectId, CancellationToken cancellationToken = default)
    {
        if (_currentSolution == null)
        {
            throw new InvalidOperationException("No solution loaded. Call LoadSolutionAsync first.");
        }

        await Task.CompletedTask; // For async signature consistency
        return _currentSolution.GetProject(projectId);
    }

    public async Task<IEnumerable<Document>> GetDocumentsAsync(ProjectId projectId, CancellationToken cancellationToken = default)
    {
        var project = await GetProjectAsync(projectId, cancellationToken);
        if (project == null)
        {
            return Enumerable.Empty<Document>();
        }

        // Filter out generated files and focus on source files
        return project.Documents.Where(doc => 
            doc.FilePath != null && 
            !doc.FilePath.Contains(".g.cs") && 
            !doc.FilePath.Contains(".designer.cs") &&
            doc.SourceCodeKind == SourceCodeKind.Regular);
    }

    public async Task DisposeWorkspaceAsync()
    {
        if (_workspace != null)
        {
            _workspace.WorkspaceFailed -= OnWorkspaceFailed;
            _workspace.Dispose();
            _workspace = null;
            _currentSolution = null;
        }

        await Task.CompletedTask;
    }

    private void OnWorkspaceFailed(object? sender, WorkspaceDiagnosticEventArgs e)
    {
        // Log workspace diagnostics but don't throw - many warnings are non-critical
        if (e.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
        {
            _logger.LogWarning("Workspace diagnostic: {Message}", e.Diagnostic.Message);
        }
        else
        {
            _logger.LogDebug("Workspace diagnostic: {Message}", e.Diagnostic.Message);
        }
    }

    private static void EnsureMSBuildRegistered()
    {
        lock (_lock)
        {
            if (!_msbuildRegistered)
            {
                try
                {
                    if (!MSBuildLocator.IsRegistered)
                    {
                        MSBuildLocator.RegisterDefaults();
                    }
                    _msbuildRegistered = true;
                }
                catch (Exception)
                {
                    // MSBuild registration can fail in some environments
                    // Continue without registration - it may still work
                }
            }
        }
    }

    public void Dispose()
    {
        DisposeWorkspaceAsync().GetAwaiter().GetResult();
    }
}