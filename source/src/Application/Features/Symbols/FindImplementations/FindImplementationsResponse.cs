namespace RoslynAnalyzer.Application.Features.Symbols.FindImplementations;

public sealed record FindImplementationsResponse(
    InterfaceInfo Interface,
    ImplementationInfo[] Implementations,
    int TotalCount
);

public sealed record InterfaceInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);

public sealed record ImplementationInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);