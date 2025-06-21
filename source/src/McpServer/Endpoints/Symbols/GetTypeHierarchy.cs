using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class GetTypeHierarchy : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/hierarchy", async (
            string typeName,
            string? direction,
            bool includeInterfaces,
            ISymbolIndexRepository repository,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Get the target type
                var typeSymbols = await repository.GetSymbolsByKindAsync(SymbolKind.Class, cancellationToken: cancellationToken);
                var interfaceSymbols = await repository.GetSymbolsByKindAsync(SymbolKind.Interface, cancellationToken: cancellationToken);
                
                var allTypes = typeSymbols.Concat(interfaceSymbols);
                var targetType = allTypes.FirstOrDefault(t => t.SymbolName == typeName);
                
                if (targetType == null)
                {
                    return CustomResults.Problem("Type not found", $"No type found with name '{typeName}'", 404);
                }

                // Get type hierarchies
                var typeHierarchies = await repository.GetTypeHierarchyAsync(typeName, cancellationToken);

                var baseTypes = new List<object>();
                var derivedTypes = new List<object>();
                var implementedInterfaces = new List<object>();
                var interfaceImplementations = new List<object>();

                foreach (var hierarchy in typeHierarchies)
                {
                    var hierarchyDirection = direction?.ToUpperInvariant();
                    
                    if (hierarchyDirection == null || hierarchyDirection == "BASETYPES" || hierarchyDirection == "BOTH")
                    {
                        if (hierarchy.DerivedSymbol.SymbolName == typeName && hierarchy.RelationshipKind == TypeRelationshipKind.BaseClass)
                        {
                            // This type derives from BaseSymbol
                            baseTypes.Add(new
                            {
                                name = hierarchy.BaseSymbol.SymbolName,
                                filePath = hierarchy.BaseSymbol.DeclarationFile,
                                line = hierarchy.BaseSymbol.DeclarationLine,
                                fullyQualifiedName = hierarchy.BaseSymbol.FullyQualifiedName
                            });
                        }
                        else if (hierarchy.DerivedSymbol.SymbolName == typeName && hierarchy.RelationshipKind == TypeRelationshipKind.Implementation && includeInterfaces)
                        {
                            implementedInterfaces.Add(new
                            {
                                name = hierarchy.BaseSymbol.SymbolName,
                                filePath = hierarchy.BaseSymbol.DeclarationFile,
                                line = hierarchy.BaseSymbol.DeclarationLine,
                                fullyQualifiedName = hierarchy.BaseSymbol.FullyQualifiedName
                            });
                        }
                    }

                    if (hierarchyDirection == null || hierarchyDirection == "DERIVEDTYPES" || hierarchyDirection == "BOTH")
                    {
                        if (hierarchy.BaseSymbol.SymbolName == typeName && hierarchy.RelationshipKind == TypeRelationshipKind.BaseClass)
                        {
                            // Other types derive from this type
                            derivedTypes.Add(new
                            {
                                name = hierarchy.DerivedSymbol.SymbolName,
                                filePath = hierarchy.DerivedSymbol.DeclarationFile,
                                line = hierarchy.DerivedSymbol.DeclarationLine,
                                fullyQualifiedName = hierarchy.DerivedSymbol.FullyQualifiedName
                            });
                        }
                        else if (hierarchy.BaseSymbol.SymbolName == typeName && hierarchy.RelationshipKind == TypeRelationshipKind.Implementation && includeInterfaces)
                        {
                            interfaceImplementations.Add(new
                            {
                                name = hierarchy.DerivedSymbol.SymbolName,
                                filePath = hierarchy.DerivedSymbol.DeclarationFile,
                                line = hierarchy.DerivedSymbol.DeclarationLine,
                                fullyQualifiedName = hierarchy.DerivedSymbol.FullyQualifiedName
                            });
                        }
                    }
                }

                var response = new
                {
                    type = new
                    {
                        name = targetType.SymbolName,
                        filePath = targetType.DeclarationFile,
                        line = targetType.DeclarationLine,
                        fullyQualifiedName = targetType.FullyQualifiedName
                    },
                    baseTypes = baseTypes.ToArray(),
                    derivedTypes = derivedTypes.ToArray(),
                    implementedInterfaces = implementedInterfaces.ToArray(),
                    interfaceImplementations = interfaceImplementations.ToArray()
                };

                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error getting type hierarchy", ex.Message, 500);
            }
        })
        .WithName("GetTypeHierarchy")
        .WithTags(Tags.Symbols)
        .WithSummary("Get inheritance hierarchy and interface implementations")
        .WithDescription("Gets the inheritance hierarchy for a type, including base types, derived types, and interface relationships")
        .Produces(200, typeof(object))
        .Produces(404)
        .Produces(500);
    }
}