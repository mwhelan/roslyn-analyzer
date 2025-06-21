namespace RoslynAnalyzer.Application.Features.Symbols.InitializeIndex;

public sealed record InitializeIndexResponse(
    bool Success,
    string? ErrorMessage,
    TimeSpan Duration,
    int SymbolsIndexed,
    int ReferencesIndexed,
    int RelationshipsIndexed);