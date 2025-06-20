using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Service for accessing compilation and semantic model information
/// </summary>
public sealed class CompilationService : ICompilationService
{
    private readonly ILogger<CompilationService> _logger;

    public CompilationService(ILogger<CompilationService> logger)
    {
        _logger = logger;
    }

    public async Task<Compilation?> GetCompilationAsync(Project project, CancellationToken cancellationToken = default)
    {
        try
        {
            var compilation = await project.GetCompilationAsync(cancellationToken);
            
            if (compilation == null)
            {
                _logger.LogWarning("Failed to get compilation for project {ProjectName}", project.Name);
                return null;
            }

            // Log compilation diagnostics if there are errors
            var errors = compilation.GetDiagnostics(cancellationToken)
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .ToList();

            if (errors.Any())
            {
                _logger.LogWarning("Project {ProjectName} has {ErrorCount} compilation errors", 
                    project.Name, errors.Count);
                
                // Log first few errors for debugging
                foreach (var error in errors.Take(3))
                {
                    _logger.LogDebug("Compilation error: {Error}", error.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            return compilation;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting compilation for project {ProjectName}", project.Name);
            return null;
        }
    }

    public async Task<SemanticModel?> GetSemanticModelAsync(Document document, CancellationToken cancellationToken = default)
    {
        try
        {
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            
            if (semanticModel == null)
            {
                _logger.LogWarning("Failed to get semantic model for document {DocumentName}", 
                    document.Name);
            }

            return semanticModel;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting semantic model for document {DocumentName}", 
                document.Name);
            return null;
        }
    }

    public async Task<IEnumerable<SyntaxTree>> GetSyntaxTreesAsync(Project project, CancellationToken cancellationToken = default)
    {
        try
        {
            var compilation = await GetCompilationAsync(project, cancellationToken);
            
            if (compilation == null)
            {
                return Enumerable.Empty<SyntaxTree>();
            }

            return compilation.SyntaxTrees;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting syntax trees for project {ProjectName}", project.Name);
            return Enumerable.Empty<SyntaxTree>();
        }
    }
}