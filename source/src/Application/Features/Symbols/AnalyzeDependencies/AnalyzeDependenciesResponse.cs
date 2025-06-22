namespace RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;

public sealed record AnalyzeDependenciesResponse(
    string Target,
    string TargetType,
    DependencyInfo[] Dependencies,
    DependencyInfo[] Dependents
);

public sealed record DependencyInfo(
    string Name,
    string Kind,
    string FilePath,
    int UsageCount,
    string FullyQualifiedName
);