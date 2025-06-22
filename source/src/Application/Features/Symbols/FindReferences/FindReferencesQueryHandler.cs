using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.FindReferences;

public sealed class FindReferencesQueryHandler : IQueryHandler<FindReferencesQuery, FindReferencesResponse>
{
    private readonly IFindReferencesRepository _repository;
    private readonly ILogger<FindReferencesQueryHandler> _logger;

    public FindReferencesQueryHandler(
        IFindReferencesRepository repository,
        ILogger<FindReferencesQueryHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<FindReferencesResponse>> Handle(
        FindReferencesQuery query, 
        CancellationToken cancellationToken)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(query.SymbolName))
        {
            return Result.Failure<FindReferencesResponse>(
                Error.Problem("FindReferences.SymbolNameRequired", "Symbol name is required"));
        }

        _logger.LogDebug("Finding references for symbol {SymbolName} of kind {SymbolKind}", 
            query.SymbolName, query.SymbolKind);

        // Use repository to get symbol references with complete object graph
        var symbolReferences = await _repository.FindReferencesAsync(
            query.SymbolName, 
            query.SymbolKind, 
            query.ProjectScope, 
            cancellationToken);

        // Map to DTOs for response
        var references = symbolReferences.Select(r => new SymbolReferenceDto(
            r.FilePath,
            r.Line,
            r.Column,
            r.CodeSnippet,
            r.UsageKind.ToString())).ToList();

        _logger.LogDebug("Found {ReferenceCount} references for symbol {SymbolName}", 
            references.Count, query.SymbolName);

        var response = new FindReferencesResponse(references, references.Count);
        
        return Result.Success(response);
    }
}