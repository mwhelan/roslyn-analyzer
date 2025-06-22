using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class GetCallGraph : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/callgraph", async (
            string methodName,
            string? className,
            string? direction,
            int maxDepth,
            IQueryHandler<GetCallGraphQuery, GetCallGraphResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetCallGraphQuery(methodName, className, direction, maxDepth);
            
            Result<GetCallGraphResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok<GetCallGraphResponse>, CustomResults.Problem);
        })
        .WithName("GetCallGraph")
        .WithTags(Tags.Symbols)
        .WithSummary("Trace method calls to understand execution flow")
        .WithDescription("Gets the call graph for a method, showing callers and callees")
        .Produces<GetCallGraphResponse>(200)
        .Produces(400)
        .Produces(404)
        .Produces(500);
    }
}