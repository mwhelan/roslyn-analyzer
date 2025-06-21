namespace RoslynAnalyzer.Application.Features.Symbols.FindReferences;

public sealed record FindReferencesResponse(
    IReadOnlyList<SymbolReferenceDto> References,
    int TotalCount);

public sealed record SymbolReferenceDto(
    string FilePath,
    int Line,
    int Column,
    string CodeSnippet,
    string UsageKind);