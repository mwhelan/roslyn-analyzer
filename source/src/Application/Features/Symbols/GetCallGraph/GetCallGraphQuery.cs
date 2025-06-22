using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;

public sealed record GetCallGraphQuery(
    string MethodName,
    string? ClassName = null,
    string? Direction = null,
    int MaxDepth = 10
) : IQuery<GetCallGraphResponse>;