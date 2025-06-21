using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class FindReferences : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/references", async (
            string symbolName,
            string? symbolKind,
            string? projectScope,
            ISymbolIndexRepository repository,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Parse symbol kind if provided
                SymbolKind? kind = null;
                if (!string.IsNullOrEmpty(symbolKind) && Enum.TryParse<SymbolKind>(symbolKind, true, out var parsedKind))
                {
                    kind = parsedKind;
                }

                // Find references using the repository
                var references = await repository.FindReferencesAsync(symbolName, kind, cancellationToken);

                // Filter by project scope if specified
                if (!string.IsNullOrEmpty(projectScope))
                {
                    references = references.Where(r => r.Symbol.ProjectId == projectScope);
                }

                // Convert to response format matching the MCP specification
                var response = new
                {
                    references = references.Select(r => new
                    {
                        filePath = r.FilePath,
                        line = r.Line,
                        column = r.Column,
                        codeSnippet = r.CodeSnippet,
                        usageKind = r.UsageKind.ToString()
                    }).ToArray(),
                    totalCount = references.Count()
                };

                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error finding symbol references", ex.Message, 500);
            }
        })
        .WithName("FindReferences")
        .WithTags(Tags.Symbols)
        .WithSummary("Find all references to a specific symbol")
        .WithDescription("Finds all references to a symbol (class, method, property, etc.) across the codebase")
        .Produces(200, typeof(object))
        .Produces(400)
        .Produces(500);
    }
}