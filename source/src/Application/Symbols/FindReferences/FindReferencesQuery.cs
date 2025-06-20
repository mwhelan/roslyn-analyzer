using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Application.Symbols.FindReferences;

public sealed record FindReferencesQuery(
    string SymbolName,
    SymbolKind? SymbolKind = null,
    string? ProjectScope = null) : IQuery<FindReferencesResponse>;