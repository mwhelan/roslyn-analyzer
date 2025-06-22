using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class FindReferences : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/references", async (
            string symbolName,
            string? symbolKind,
            string? projectScope,
            IQueryHandler<FindReferencesQuery, FindReferencesResponse> handler,
            CancellationToken cancellationToken) =>
        {
            // Parse symbol kind if provided
            SymbolKind? kind = null;
            if (!string.IsNullOrEmpty(symbolKind) && Enum.TryParse<SymbolKind>(symbolKind, true, out var parsedKind))
            {
                kind = parsedKind;
            }

            var query = new FindReferencesQuery(symbolName, kind, projectScope);
            
            Result<FindReferencesResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok<FindReferencesResponse>, CustomResults.Problem);
        })
        .WithName("FindReferences")
        .WithTags(Tags.Symbols)
        .WithSummary("Find all references to a specific symbol")
        .WithDescription("Finds all references to a symbol (class, method, property, etc.) across the codebase")
        .Produces<FindReferencesResponse>(200)
        .Produces(400)
        .Produces(500);
    }
}