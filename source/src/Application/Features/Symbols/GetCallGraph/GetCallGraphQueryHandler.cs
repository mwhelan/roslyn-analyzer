using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;

public sealed class GetCallGraphQueryHandler : IQueryHandler<GetCallGraphQuery, GetCallGraphResponse>
{
    private readonly ISymbolIndexRepository _repository;

    public GetCallGraphQueryHandler(ISymbolIndexRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<GetCallGraphResponse>> Handle(GetCallGraphQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.MethodName))
        {
            return Result.Failure<GetCallGraphResponse>(
                Error.Problem("GetCallGraph.MethodNameRequired", "MethodName is required"));
        }

        if (query.MaxDepth <= 0)
        {
            return Result.Failure<GetCallGraphResponse>(
                Error.Problem("GetCallGraph.InvalidMaxDepth", "MaxDepth must be greater than 0"));
        }

        var callRelations = await _repository.GetCallGraphAsync(query.MethodName, query.ClassName, cancellationToken);

        // Find the target method
        var targetMethod = callRelations
            .SelectMany(r => new[] { r.CallerSymbol, r.CalleeSymbol })
            .FirstOrDefault(s => s.SymbolName == query.MethodName && 
                                (string.IsNullOrEmpty(query.ClassName) || s.FullyQualifiedName.Contains(query.ClassName)));

        if (targetMethod == null)
        {
            // Return empty results for non-existent method
            var emptyMethod = new MethodInfo(
                query.MethodName,
                query.ClassName ?? string.Empty,
                string.Empty,
                0,
                $"{query.ClassName}.{query.MethodName}"
            );
            
            return Result.Success(new GetCallGraphResponse(
                emptyMethod,
                Array.Empty<MethodInfo>(),
                Array.Empty<MethodInfo>()
            ));
        }

        var callers = new List<MethodInfo>();
        var callees = new List<MethodInfo>();

        var hierarchyDirection = query.Direction?.ToUpperInvariant();

        if (hierarchyDirection == null || hierarchyDirection == "CALLERS" || hierarchyDirection == "BOTH")
        {
            // Find methods that call this method
            var callerRelations = callRelations
                .Where(r => r.CalleeSymbol.SymbolName == query.MethodName && 
                           (string.IsNullOrEmpty(query.ClassName) || r.CalleeSymbol.FullyQualifiedName.Contains(query.ClassName)))
                .GroupBy(r => r.CallerSymbol)
                .Take(query.MaxDepth);

            foreach (var group in callerRelations)
            {
                var caller = group.Key;
                var callSites = group.Select(r => new CallSiteInfo(
                    r.FilePath,
                    r.Line,
                    r.Column
                )).ToArray();

                callers.Add(new MethodInfo(
                    caller.SymbolName,
                    ExtractClassName(caller.FullyQualifiedName),
                    caller.DeclarationFile,
                    caller.DeclarationLine,
                    caller.FullyQualifiedName,
                    callSites
                ));
            }
        }

        if (hierarchyDirection == null || hierarchyDirection == "CALLEES" || hierarchyDirection == "BOTH")
        {
            // Find methods that this method calls
            var calleeRelations = callRelations
                .Where(r => r.CallerSymbol.SymbolName == query.MethodName && 
                           (string.IsNullOrEmpty(query.ClassName) || r.CallerSymbol.FullyQualifiedName.Contains(query.ClassName)))
                .GroupBy(r => r.CalleeSymbol)
                .Take(query.MaxDepth);

            foreach (var group in calleeRelations)
            {
                var callee = group.Key;
                var callSites = group.Select(r => new CallSiteInfo(
                    r.FilePath,
                    r.Line,
                    r.Column
                )).ToArray();

                callees.Add(new MethodInfo(
                    callee.SymbolName,
                    ExtractClassName(callee.FullyQualifiedName),
                    callee.DeclarationFile,
                    callee.DeclarationLine,
                    callee.FullyQualifiedName,
                    callSites
                ));
            }
        }

        var response = new GetCallGraphResponse(
            new MethodInfo(
                targetMethod.SymbolName,
                ExtractClassName(targetMethod.FullyQualifiedName),
                targetMethod.DeclarationFile,
                targetMethod.DeclarationLine,
                targetMethod.FullyQualifiedName
            ),
            callers.ToArray(),
            callees.ToArray()
        );

        return Result.Success(response);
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