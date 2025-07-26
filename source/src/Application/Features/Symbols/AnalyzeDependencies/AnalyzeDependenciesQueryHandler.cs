using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;

public sealed class AnalyzeDependenciesQueryHandler : IQueryHandler<AnalyzeDependenciesQuery, AnalyzeDependenciesResponse>
{
    private readonly IApplicationDbContext _dbContext;

    public AnalyzeDependenciesQueryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<AnalyzeDependenciesResponse>> Handle(AnalyzeDependenciesQuery query, CancellationToken cancellationToken)
    {
        // Validate target
        if (string.IsNullOrWhiteSpace(query.Target))
        {
            return Result.Failure<AnalyzeDependenciesResponse>(
                Error.Problem("AnalyzeDependencies.TargetRequired", "Target is required"));
        }

        // Validate target type
        if (!IsValidTargetType(query.TargetType, out var symbolKind, out var isNamespace))
        {
            return Result.Failure<AnalyzeDependenciesResponse>(
                Error.Problem("AnalyzeDependencies.InvalidTargetType",
                "Target type must be one of: Class, Interface, Enum, Namespace"));
        }

        var dependencies = new List<DependencyInfo>();
        var dependents = new List<DependencyInfo>();

        if (isNamespace)
        {
            var result = await AnalyzeNamespaceDependencies(query, dependencies, dependents, cancellationToken);
            if (result.IsFailure)
            {
                return result;
            }
        }
        else
        {
            var result = await AnalyzeSymbolDependencies(query, symbolKind!.Value, dependencies, dependents, cancellationToken);
            if (result.IsFailure)
            {
                return result;
            }
        }

        var response = new AnalyzeDependenciesResponse(
            query.Target,
            query.TargetType,
            dependencies.ToArray(),
            dependents.ToArray()
        );

        return Result.Success(response);
    }

    private static bool IsValidTargetType(string targetType, out SymbolKind? symbolKind, out bool isNamespace)
    {
        symbolKind = null;
        isNamespace = false;

        if (string.Equals(targetType, "namespace", StringComparison.OrdinalIgnoreCase))
        {
            isNamespace = true;
            return true;
        }

        if (Enum.TryParse<SymbolKind>(targetType, true, out var kind))
        {
            symbolKind = kind;
            return true;
        }

        return false;
    }

    private async Task<Result<AnalyzeDependenciesResponse>> AnalyzeNamespaceDependencies(
        AnalyzeDependenciesQuery query,
        List<DependencyInfo> dependencies,
        List<DependencyInfo> dependents,
        CancellationToken cancellationToken)
    {
        // Find all symbols in the namespace
        var namespaceSymbols = await _dbContext.SymbolIndexes
            .Where(s => s.FullyQualifiedName.StartsWith(query.Target + "."))
            .ToListAsync(cancellationToken);

        if (!namespaceSymbols.Any())
        {
            // Return empty results for non-existent namespace
            return Result.Success(new AnalyzeDependenciesResponse(
                query.Target,
                query.TargetType,
                dependencies.ToArray(),
                dependents.ToArray()
            ));
        }

        var symbolIds = namespaceSymbols.Select(s => s.Id).ToList();

        if (query.IncludeDependencies)
        {
            // What the namespace depends on
            var namespaceDependencies = await _dbContext.DependencyRelations
                .Include(d => d.ToSymbol)
                .Where(d => symbolIds.Contains(d.FromSymbolId))
                .GroupBy(d => d.ToSymbol)
                .Select(g => new
                {
                    Symbol = g.Key,
                    UsageCount = g.Sum(d => d.UsageCount)
                })
                .ToListAsync(cancellationToken);

            dependencies.AddRange(namespaceDependencies.Select(d => new DependencyInfo(
                d.Symbol.SymbolName,
                d.Symbol.Kind.ToString(),
                d.Symbol.DeclarationFile,
                d.UsageCount,
                d.Symbol.FullyQualifiedName
            )));
        }

        if (query.IncludeDependents)
        {
            // What depends on the namespace
            var namespaceDependents = await _dbContext.DependencyRelations
                .Include(d => d.FromSymbol)
                .Where(d => symbolIds.Contains(d.ToSymbolId))
                .GroupBy(d => d.FromSymbol)
                .Select(g => new
                {
                    Symbol = g.Key,
                    UsageCount = g.Sum(d => d.UsageCount)
                })
                .ToListAsync(cancellationToken);

            dependents.AddRange(namespaceDependents.Select(d => new DependencyInfo(
                d.Symbol.SymbolName,
                d.Symbol.Kind.ToString(),
                d.Symbol.DeclarationFile,
                d.UsageCount,
                d.Symbol.FullyQualifiedName
            )));
        }

        return Result.Success<AnalyzeDependenciesResponse>(new AnalyzeDependenciesResponse(
            query.Target,
            query.TargetType,
            dependencies.ToArray(),
            dependents.ToArray()
        ));
    }

    private async Task<Result<AnalyzeDependenciesResponse>> AnalyzeSymbolDependencies(
        AnalyzeDependenciesQuery query,
        SymbolKind symbolKind,
        List<DependencyInfo> dependencies,
        List<DependencyInfo> dependents,
        CancellationToken cancellationToken)
    {
        // Find the target symbol
        var targetSymbol = await _dbContext.SymbolIndexes
            .FirstOrDefaultAsync(s => s.SymbolName == query.Target && s.Kind == symbolKind, cancellationToken);

        if (targetSymbol == null)
        {
            // Return empty results for non-existent symbol
            return Result.Success(new AnalyzeDependenciesResponse(
                query.Target,
                query.TargetType,
                dependencies.ToArray(),
                dependents.ToArray()
            ));
        }

        if (query.IncludeDependencies)
        {
            // What this symbol depends on
            var symbolDependencies = await _dbContext.DependencyRelations
                .Include(d => d.ToSymbol)
                .Where(d => d.FromSymbolId == targetSymbol.Id)
                .ToListAsync(cancellationToken);

            dependencies.AddRange(symbolDependencies.Select(d => new DependencyInfo(
                d.ToSymbol.SymbolName,
                d.ToSymbol.Kind.ToString(),
                d.ToSymbol.DeclarationFile,
                d.UsageCount,
                d.ToSymbol.FullyQualifiedName
            )));
        }

        if (query.IncludeDependents)
        {
            // What depends on this symbol
            var symbolDependents = await _dbContext.DependencyRelations
                .Include(d => d.FromSymbol)
                .Where(d => d.ToSymbolId == targetSymbol.Id)
                .ToListAsync(cancellationToken);

            dependents.AddRange(symbolDependents.Select(d => new DependencyInfo(
                d.FromSymbol.SymbolName,
                d.FromSymbol.Kind.ToString(),
                d.FromSymbol.DeclarationFile,
                d.UsageCount,
                d.FromSymbol.FullyQualifiedName
            )));
        }

        return Result.Success<AnalyzeDependenciesResponse>(new AnalyzeDependenciesResponse(
            query.Target,
            query.TargetType,
            dependencies.ToArray(),
            dependents.ToArray()
        ));
    }
}
