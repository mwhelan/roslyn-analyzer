using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;

public sealed record GetTypeHierarchyQuery(
    string TypeName,
    string? Direction = null,
    bool IncludeInterfaces = false
) : IQuery<GetTypeHierarchyResponse>;