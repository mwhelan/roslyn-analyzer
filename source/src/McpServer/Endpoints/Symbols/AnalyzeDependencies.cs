using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class AnalyzeDependencies : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/dependencies", async (
            string target,
            string targetType,
            bool includeDependents,
            bool includeDependencies,
            IApplicationDbContext dbContext,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Validate target type
                if (!Enum.TryParse<SymbolKind>(targetType, true, out var symbolKind) && !string.Equals(targetType, "namespace", StringComparison.OrdinalIgnoreCase))
                {
                    return CustomResults.Problem("Invalid target type", 
                        $"Target type must be one of: Class, Interface, Enum, Namespace", 400);
                }

                var dependencies = new List<object>();
                var dependents = new List<object>();

                if (string.Equals(targetType, "namespace", StringComparison.OrdinalIgnoreCase))
                {
                    // Handle namespace dependencies - find all symbols in the namespace
                    var namespaceSymbols = await dbContext.SymbolIndexes
                        .Where(s => s.FullyQualifiedName.StartsWith(target + "."))
                        .ToListAsync(cancellationToken);

                    if (!namespaceSymbols.Any())
                    {
                        return CustomResults.Problem("Namespace not found", $"No symbols found in namespace '{target}'", 404);
                    }

                    var symbolIds = namespaceSymbols.Select(s => s.Id).ToList();

                    if (includeDependencies)
                    {
                        // What the namespace depends on
                        var namespaceDependencies = await dbContext.DependencyRelations
                            .Include(d => d.ToSymbol)
                            .Where(d => symbolIds.Contains(d.FromSymbolId))
                            .GroupBy(d => d.ToSymbol)
                            .Select(g => new
                            {
                                Symbol = g.Key,
                                UsageCount = g.Sum(d => d.UsageCount)
                            })
                            .ToListAsync(cancellationToken);

                        dependencies.AddRange(namespaceDependencies.Select(d => new
                        {
                            name = d.Symbol.SymbolName,
                            kind = d.Symbol.Kind.ToString(),
                            filePath = d.Symbol.DeclarationFile,
                            usageCount = d.UsageCount,
                            fullyQualifiedName = d.Symbol.FullyQualifiedName
                        }));
                    }

                    if (includeDependents)
                    {
                        // What depends on the namespace
                        var namespaceDependents = await dbContext.DependencyRelations
                            .Include(d => d.FromSymbol)
                            .Where(d => symbolIds.Contains(d.ToSymbolId))
                            .GroupBy(d => d.FromSymbol)
                            .Select(g => new
                            {
                                Symbol = g.Key,
                                UsageCount = g.Sum(d => d.UsageCount)
                            })
                            .ToListAsync(cancellationToken);

                        dependents.AddRange(namespaceDependents.Select(d => new
                        {
                            name = d.Symbol.SymbolName,
                            kind = d.Symbol.Kind.ToString(),
                            filePath = d.Symbol.DeclarationFile,
                            usageCount = d.UsageCount,
                            fullyQualifiedName = d.Symbol.FullyQualifiedName
                        }));
                    }
                }
                else
                {
                    // Handle class/interface/enum dependencies
                    var targetSymbol = await dbContext.SymbolIndexes
                        .FirstOrDefaultAsync(s => s.SymbolName == target && s.Kind == symbolKind, cancellationToken);

                    if (targetSymbol == null)
                    {
                        return CustomResults.Problem("Symbol not found", 
                            $"No {symbolKind} found with name '{target}'", 404);
                    }

                    if (includeDependencies)
                    {
                        // What this symbol depends on
                        var symbolDependencies = await dbContext.DependencyRelations
                            .Include(d => d.ToSymbol)
                            .Where(d => d.FromSymbolId == targetSymbol.Id)
                            .ToListAsync(cancellationToken);

                        dependencies.AddRange(symbolDependencies.Select(d => new
                        {
                            name = d.ToSymbol.SymbolName,
                            kind = d.ToSymbol.Kind.ToString(),
                            filePath = d.ToSymbol.DeclarationFile,
                            usageCount = d.UsageCount,
                            fullyQualifiedName = d.ToSymbol.FullyQualifiedName
                        }));
                    }

                    if (includeDependents)
                    {
                        // What depends on this symbol
                        var symbolDependents = await dbContext.DependencyRelations
                            .Include(d => d.FromSymbol)
                            .Where(d => d.ToSymbolId == targetSymbol.Id)
                            .ToListAsync(cancellationToken);

                        dependents.AddRange(symbolDependents.Select(d => new
                        {
                            name = d.FromSymbol.SymbolName,
                            kind = d.FromSymbol.Kind.ToString(),
                            filePath = d.FromSymbol.DeclarationFile,
                            usageCount = d.UsageCount,
                            fullyQualifiedName = d.FromSymbol.FullyQualifiedName
                        }));
                    }
                }

                var response = new
                {
                    target = target,
                    targetType = targetType,
                    dependencies = dependencies.ToArray(),
                    dependents = dependents.ToArray()
                };

                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error analyzing dependencies", ex.Message, 500);
            }
        })
        .WithName("AnalyzeDependencies")
        .WithTags(Tags.Symbols)
        .WithSummary("Get all dependencies of a class or namespace")
        .WithDescription("Analyzes dependencies for a class, interface, enum, or namespace")
        .Produces(200, typeof(object))
        .Produces(400)
        .Produces(404)
        .Produces(500);
    }
}