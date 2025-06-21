using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.McpServer.Infrastructure;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class FindImplementations : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/implementations", async (
            string interfaceName,
            bool includeAbstractClasses,
            ISymbolIndexRepository repository,
            IApplicationDbContext dbContext,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Find the interface or abstract class
                var targetSymbol = await dbContext.SymbolIndexes
                    .FirstOrDefaultAsync(s => s.SymbolName == interfaceName &&
                                            (s.Kind == SymbolKind.Interface ||
                                             includeAbstractClasses && s.Kind == SymbolKind.Class),
                                       cancellationToken);

                if (targetSymbol == null)
                {
                    return CustomResults.Problem("Interface not found",
                        $"No interface found with name '{interfaceName}'" +
                        (includeAbstractClasses ? " (or abstract class)" : ""), 404);
                }

                // Get type hierarchies to find implementations
                var typeHierarchies = await repository.GetTypeHierarchyAsync(interfaceName, cancellationToken);

                var implementations = new List<object>();

                foreach (var hierarchy in typeHierarchies)
                {
                    // Find types that implement this interface/abstract class
                    if (hierarchy.BaseSymbol.SymbolName == interfaceName &&
                        hierarchy.RelationshipKind == TypeRelationshipKind.Implementation)
                    {
                        var implementation = hierarchy.DerivedSymbol;

                        // Get additional information about the implementation
                        var implementationMethods = await dbContext.SymbolIndexes
                            .Where(s => s.Kind == SymbolKind.Method &&
                                       s.FullyQualifiedName.StartsWith(implementation.FullyQualifiedName + "."))
                            .ToListAsync(cancellationToken);

                        implementations.Add(new
                        {
                            name = implementation.SymbolName,
                            filePath = implementation.DeclarationFile,
                            line = implementation.DeclarationLine,
                            fullyQualifiedName = implementation.FullyQualifiedName,
                            kind = implementation.Kind.ToString(),
                            methodCount = implementationMethods.Count,
                            methods = implementationMethods.Select(m => new
                            {
                                name = m.SymbolName,
                                line = m.DeclarationLine,
                                fullyQualifiedName = m.FullyQualifiedName
                            }).ToArray()
                        });
                    }
                }

                // Also check for base class relationships if including abstract classes
                if (includeAbstractClasses && targetSymbol.Kind == SymbolKind.Class)
                {
                    var baseClassImplementations = typeHierarchies
                        .Where(h => h.BaseSymbol.SymbolName == interfaceName &&
                                   h.RelationshipKind == TypeRelationshipKind.BaseClass);

                    foreach (var hierarchy in baseClassImplementations)
                    {
                        var implementation = hierarchy.DerivedSymbol;

                        var implementationMethods = await dbContext.SymbolIndexes
                            .Where(s => s.Kind == SymbolKind.Method &&
                                       s.FullyQualifiedName.StartsWith(implementation.FullyQualifiedName + "."))
                            .ToListAsync(cancellationToken);

                        implementations.Add(new
                        {
                            name = implementation.SymbolName,
                            filePath = implementation.DeclarationFile,
                            line = implementation.DeclarationLine,
                            fullyQualifiedName = implementation.FullyQualifiedName,
                            kind = implementation.Kind.ToString(),
                            methodCount = implementationMethods.Count,
                            methods = implementationMethods.Select(m => new
                            {
                                name = m.SymbolName,
                                line = m.DeclarationLine,
                                fullyQualifiedName = m.FullyQualifiedName
                            }).ToArray()
                        });
                    }
                }

                var response = new
                {
                    interfaceOrAbstractClass = new
                    {
                        name = targetSymbol.SymbolName,
                        filePath = targetSymbol.DeclarationFile,
                        line = targetSymbol.DeclarationLine,
                        fullyQualifiedName = targetSymbol.FullyQualifiedName,
                        kind = targetSymbol.Kind.ToString()
                    },
                    implementations = implementations.ToArray(),
                    totalCount = implementations.Count
                };

                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error finding implementations", ex.Message, 500);
            }
        })
        .WithName("FindImplementations")
        .WithTags(Tags.Symbols)
        .WithSummary("Find all implementations of an interface or abstract class")
        .WithDescription("Finds all concrete implementations of an interface or abstract class")
        .Produces(200, typeof(object))
        .Produces(404)
        .Produces(500);
    }
}