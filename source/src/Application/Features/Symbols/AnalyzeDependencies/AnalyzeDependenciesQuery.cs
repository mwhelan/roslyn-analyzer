using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;

public sealed record AnalyzeDependenciesQuery(
    string Target,
    string TargetType,
    bool IncludeDependents,
    bool IncludeDependencies
) : IQuery<AnalyzeDependenciesResponse>;