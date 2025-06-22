namespace RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;

public sealed record GetTypeHierarchyResponse(
    TypeInfo Type,
    TypeInfo[] BaseTypes,
    TypeInfo[] DerivedTypes,
    TypeInfo[] Interfaces
);

public sealed record TypeInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);