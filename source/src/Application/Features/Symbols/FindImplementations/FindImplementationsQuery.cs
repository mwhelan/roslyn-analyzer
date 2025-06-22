using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Symbols.FindImplementations;

public sealed record FindImplementationsQuery(
    string InterfaceName,
    bool IncludeAbstractClasses = false
) : IQuery<FindImplementationsResponse>;