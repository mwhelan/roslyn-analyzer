using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Repositories;

/// <summary>
/// Repository implementation for finding symbol references.
/// Each method handles the complete database operation and object graph loading.
/// </summary>
public sealed class FindReferencesRepository : IFindReferencesRepository
{
    private readonly IApplicationDbContext _dbContext;

    public FindReferencesRepository(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<SymbolReference>> FindReferencesAsync(
        string symbolName, 
        SymbolKind? symbolKind = null, 
        string? projectScope = null, 
        CancellationToken cancellationToken = default)
    {
        // Build the query with all necessary joins and filtering
        var query = _dbContext.SymbolReferences
            .Include(r => r.Symbol)
            .Where(r => r.Symbol.SymbolName == symbolName);

        // Apply symbol kind filter if specified
        if (symbolKind.HasValue)
        {
            query = query.Where(r => r.Symbol.Kind == symbolKind.Value);
        }

        // Apply project scope filter if specified
        if (!string.IsNullOrEmpty(projectScope))
        {
            query = query.Where(r => r.Symbol.ProjectId == projectScope);
        }

        // Execute query and return materialized results
        return await query
            .OrderBy(r => r.FilePath)
            .ThenBy(r => r.Line)
            .ThenBy(r => r.Column)
            .ToListAsync(cancellationToken);
    }
}