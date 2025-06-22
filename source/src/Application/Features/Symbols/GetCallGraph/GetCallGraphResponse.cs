namespace RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;

public sealed record GetCallGraphResponse(
    MethodInfo Method,
    MethodInfo[] Callers,
    MethodInfo[] Callees
);

public sealed record MethodInfo(
    string Name,
    string ClassName,
    string FilePath,
    int Line,
    string FullyQualifiedName,
    CallSiteInfo[]? CallSites = null
);

public sealed record CallSiteInfo(
    string FilePath,
    int Line,
    int Column
);