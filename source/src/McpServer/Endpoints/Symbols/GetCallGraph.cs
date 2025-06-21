using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class GetCallGraph : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/callgraph", async (
            string methodName,
            string? className,
            string? direction,
            int maxDepth,
            ISymbolIndexRepository repository,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Get call graph using the repository
                var callRelations = await repository.GetCallGraphAsync(methodName, className, cancellationToken);

                // Find the target method
                var targetMethod = callRelations
                    .SelectMany(r => new[] { r.CallerSymbol, r.CalleeSymbol })
                    .FirstOrDefault(s => s.SymbolName == methodName && 
                                        (string.IsNullOrEmpty(className) || s.FullyQualifiedName.Contains(className)));

                if (targetMethod == null)
                {
                    return CustomResults.Problem("Method not found", $"No method found with name '{methodName}'" + 
                        (string.IsNullOrEmpty(className) ? "" : $" in class '{className}'"), 404);
                }

                var callers = new List<object>();
                var callees = new List<object>();

                var hierarchyDirection = direction?.ToUpperInvariant();

                if (hierarchyDirection == null || hierarchyDirection == "CALLERS" || hierarchyDirection == "BOTH")
                {
                    // Find methods that call this method
                    var callerRelations = callRelations
                        .Where(r => r.CalleeSymbol.SymbolName == methodName && 
                                   (string.IsNullOrEmpty(className) || r.CalleeSymbol.FullyQualifiedName.Contains(className)))
                        .GroupBy(r => r.CallerSymbol)
                        .Take(maxDepth);

                    foreach (var group in callerRelations)
                    {
                        var caller = group.Key;
                        var callSites = group.Select(r => new
                        {
                            filePath = r.FilePath,
                            line = r.Line,
                            column = r.Column
                        }).ToArray();

                        callers.Add(new
                        {
                            method = new
                            {
                                name = caller.SymbolName,
                                className = ExtractClassName(caller.FullyQualifiedName),
                                filePath = caller.DeclarationFile,
                                line = caller.DeclarationLine,
                                fullyQualifiedName = caller.FullyQualifiedName
                            },
                            callSites = callSites
                        });
                    }
                }

                if (hierarchyDirection == null || hierarchyDirection == "CALLEES" || hierarchyDirection == "BOTH")
                {
                    // Find methods that this method calls
                    var calleeRelations = callRelations
                        .Where(r => r.CallerSymbol.SymbolName == methodName && 
                                   (string.IsNullOrEmpty(className) || r.CallerSymbol.FullyQualifiedName.Contains(className)))
                        .GroupBy(r => r.CalleeSymbol)
                        .Take(maxDepth);

                    foreach (var group in calleeRelations)
                    {
                        var callee = group.Key;
                        var callSites = group.Select(r => new
                        {
                            filePath = r.FilePath,
                            line = r.Line,
                            column = r.Column
                        }).ToArray();

                        callees.Add(new
                        {
                            method = new
                            {
                                name = callee.SymbolName,
                                className = ExtractClassName(callee.FullyQualifiedName),
                                filePath = callee.DeclarationFile,
                                line = callee.DeclarationLine,
                                fullyQualifiedName = callee.FullyQualifiedName
                            },
                            callSites = callSites
                        });
                    }
                }

                var response = new
                {
                    method = new
                    {
                        name = targetMethod.SymbolName,
                        className = ExtractClassName(targetMethod.FullyQualifiedName),
                        filePath = targetMethod.DeclarationFile,
                        line = targetMethod.DeclarationLine,
                        fullyQualifiedName = targetMethod.FullyQualifiedName
                    },
                    callers = callers.ToArray(),
                    callees = callees.ToArray()
                };

                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error getting call graph", ex.Message, 500);
            }
        })
        .WithName("GetCallGraph")
        .WithTags(Tags.Symbols)
        .WithSummary("Trace method calls to understand execution flow")
        .WithDescription("Gets the call graph for a method, showing callers and callees")
        .Produces(200, typeof(object))
        .Produces(404)
        .Produces(500);
    }

    private static string ExtractClassName(string fullyQualifiedName)
    {
        // Extract class name from fully qualified name
        // e.g., "MyNamespace.MyClass.MyMethod" -> "MyClass"
        var parts = fullyQualifiedName.Split('.');
        if (parts.Length >= 2)
        {
            // Return the second-to-last part (class name)
            return parts[^2];
        }
        return string.Empty;
    }
}