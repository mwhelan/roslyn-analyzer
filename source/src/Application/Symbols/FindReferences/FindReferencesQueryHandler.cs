using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Symbols.FindReferences;

internal sealed class FindReferencesQueryHandler : IQueryHandler<FindReferencesQuery, FindReferencesResponse>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ILogger<FindReferencesQueryHandler> _logger;

    public FindReferencesQueryHandler(
        IApplicationDbContext dbContext,
        ILogger<FindReferencesQueryHandler> logger)
    {
        _dbContext = dbContext;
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

        try
        {
            _logger.LogDebug("Finding references for symbol {SymbolName} of kind {SymbolKind}", 
                query.SymbolName, query.SymbolKind);

            // Build the query to find matching symbols
            var symbolQuery = _dbContext.SymbolIndexes.AsQueryable();
            
            // Filter by symbol name
            symbolQuery = symbolQuery.Where(s => s.SymbolName == query.SymbolName);
            
            // Filter by symbol kind if specified
            if (query.SymbolKind.HasValue)
            {
                symbolQuery = symbolQuery.Where(s => s.Kind == query.SymbolKind.Value);
            }
            
            // Filter by project scope if specified
            if (!string.IsNullOrWhiteSpace(query.ProjectScope))
            {
                symbolQuery = symbolQuery.Where(s => s.ProjectId == query.ProjectScope);
            }

            // Get all references for matching symbols
            var references = await _dbContext.SymbolReferences
                .Where(r => symbolQuery.Any(s => s.Id == r.SymbolIndexId))
                .OrderBy(r => r.FilePath)
                .ThenBy(r => r.Line)
                .Select(r => new SymbolReferenceDto(
                    r.FilePath,
                    r.Line,
                    r.Column,
                    r.CodeSnippet,
                    r.UsageKind.ToString()))
                .ToListAsync(cancellationToken);

            _logger.LogDebug("Found {ReferenceCount} references for symbol {SymbolName}", 
                references.Count, query.SymbolName);

            var response = new FindReferencesResponse(references, references.Count);
            
            return Result.Success(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding references for symbol {SymbolName}", query.SymbolName);
            
            return Result.Failure<FindReferencesResponse>(
                Error.Failure("FindReferences.Error", "An error occurred while finding references"));
        }
    }
}