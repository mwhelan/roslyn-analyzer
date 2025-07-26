using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;

public sealed class GetTypeHierarchyQueryHandler : IQueryHandler<GetTypeHierarchyQuery, GetTypeHierarchyResponse>
{
    private readonly ISymbolIndexRepository _repository;

    public GetTypeHierarchyQueryHandler(ISymbolIndexRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<GetTypeHierarchyResponse>> Handle(GetTypeHierarchyQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.TypeName))
        {
            return Result.Failure<GetTypeHierarchyResponse>(
                Error.Problem("GetTypeHierarchy.TypeNameRequired", "TypeName is required"));
        }

        // Get all types (classes and interfaces)
        var typeSymbols = await _repository.GetSymbolsByKindAsync(SymbolKind.Class, cancellationToken: cancellationToken);
        var interfaceSymbols = await _repository.GetSymbolsByKindAsync(SymbolKind.Interface, cancellationToken: cancellationToken);
        
        var allTypes = typeSymbols.Concat(interfaceSymbols);
        var targetType = allTypes.FirstOrDefault(t => t.SymbolName == query.TypeName);
        
        if (targetType == null)
        {
            // Return empty results for non-existent type
            var emptyType = new TypeInfo(
                query.TypeName,
                "Class", // Default to Class
                string.Empty,
                0,
                query.TypeName
            );
            
            return Result.Success(new GetTypeHierarchyResponse(
                emptyType,
                Array.Empty<TypeInfo>(),
                Array.Empty<TypeInfo>(),
                Array.Empty<TypeInfo>()
            ));
        }

        // Get type hierarchy
        var typeHierarchies = await _repository.GetTypeHierarchyAsync(query.TypeName, cancellationToken);
        
        var baseTypes = new List<TypeInfo>();
        var derivedTypes = new List<TypeInfo>();
        var interfaces = new List<TypeInfo>();

        var hierarchyDirection = query.Direction?.ToUpperInvariant();

        if (hierarchyDirection == null || hierarchyDirection == "BASE" || hierarchyDirection == "BOTH")
        {
            // Find base types (what this type inherits from)
            var baseHierarchy = typeHierarchies
                .Where(h => h.DerivedSymbol.SymbolName == query.TypeName)
                .Select(h => h.BaseSymbol)
                .Distinct();

            foreach (var baseType in baseHierarchy)
            {
                baseTypes.Add(new TypeInfo(
                    baseType.SymbolName,
                    baseType.Kind.ToString(),
                    baseType.DeclarationFile,
                    baseType.DeclarationLine,
                    baseType.FullyQualifiedName
                ));
            }
        }

        if (hierarchyDirection == null || hierarchyDirection == "DERIVED" || hierarchyDirection == "BOTH")
        {
            // Find derived types (what inherits from this type)
            var derivedHierarchy = typeHierarchies
                .Where(h => h.BaseSymbol.SymbolName == query.TypeName)
                .Select(h => h.DerivedSymbol)
                .Distinct();

            foreach (var derivedType in derivedHierarchy)
            {
                derivedTypes.Add(new TypeInfo(
                    derivedType.SymbolName,
                    derivedType.Kind.ToString(),
                    derivedType.DeclarationFile,
                    derivedType.DeclarationLine,
                    derivedType.FullyQualifiedName
                ));
            }
        }

        if (query.IncludeInterfaces)
        {
            // Find implemented interfaces
            var implementedInterfaces = typeHierarchies
                .Where(h => h.DerivedSymbol.SymbolName == query.TypeName && h.BaseSymbol.Kind == SymbolKind.Interface)
                .Select(h => h.BaseSymbol)
                .Distinct();

            foreach (var interfaceType in implementedInterfaces)
            {
                interfaces.Add(new TypeInfo(
                    interfaceType.SymbolName,
                    interfaceType.Kind.ToString(),
                    interfaceType.DeclarationFile,
                    interfaceType.DeclarationLine,
                    interfaceType.FullyQualifiedName
                ));
            }
        }

        var response = new GetTypeHierarchyResponse(
            new TypeInfo(
                targetType.SymbolName,
                targetType.Kind.ToString(),
                targetType.DeclarationFile,
                targetType.DeclarationLine,
                targetType.FullyQualifiedName
            ),
            baseTypes.ToArray(),
            derivedTypes.ToArray(),
            interfaces.ToArray()
        );

        return Result.Success(response);
    }
}