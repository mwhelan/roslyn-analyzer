using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.FindImplementations;

public sealed class FindImplementationsQueryHandler : IQueryHandler<FindImplementationsQuery, FindImplementationsResponse>
{
    private readonly IApplicationDbContext _dbContext;

    public FindImplementationsQueryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<FindImplementationsResponse>> Handle(FindImplementationsQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.InterfaceName))
        {
            return Result.Failure<FindImplementationsResponse>(
                Error.Problem("FindImplementations.InterfaceNameRequired", "InterfaceName is required"));
        }

        // Find the interface or abstract class
        var targetSymbol = await _dbContext.SymbolIndexes
            .FirstOrDefaultAsync(s => s.SymbolName == query.InterfaceName &&
                                    (s.Kind == SymbolKind.Interface ||
                                     query.IncludeAbstractClasses && s.Kind == SymbolKind.Class),
                               cancellationToken);

        if (targetSymbol == null)
        {
            var errorMessage = $"No interface found with name '{query.InterfaceName}'";
            if (query.IncludeAbstractClasses)
            {
                errorMessage = $"No interface or abstract class found with name '{query.InterfaceName}'";
            }
            return Result.Failure<FindImplementationsResponse>(
                Error.NotFound("FindImplementations.InterfaceNotFound", errorMessage));
        }

        // Find implementations through type hierarchy relationships
        var implementations = await _dbContext.TypeHierarchies
            .Include(th => th.DerivedSymbol)
            .Where(th => th.BaseSymbol.SymbolName == query.InterfaceName &&
                        th.RelationshipKind == TypeRelationshipKind.Implementation)
            .Select(th => th.DerivedSymbol)
            .OrderBy(s => s.SymbolName)
            .ToListAsync(cancellationToken);

        var implementationInfos = implementations.Select(impl => new ImplementationInfo(
            impl.SymbolName,
            impl.Kind.ToString(),
            impl.DeclarationFile,
            impl.DeclarationLine,
            impl.FullyQualifiedName
        )).ToArray();

        var response = new FindImplementationsResponse(
            new InterfaceInfo(
                targetSymbol.SymbolName,
                targetSymbol.Kind.ToString(),
                targetSymbol.DeclarationFile,
                targetSymbol.DeclarationLine,
                targetSymbol.FullyQualifiedName
            ),
            implementationInfos,
            implementationInfos.Length
        );

        return Result.Success(response);
    }
}