using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class GetTypeHierarchy : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/hierarchy", async (
            string typeName,
            string? direction,
            bool includeInterfaces,
            IQueryHandler<GetTypeHierarchyQuery, GetTypeHierarchyResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetTypeHierarchyQuery(typeName, direction, includeInterfaces);
            
            Result<GetTypeHierarchyResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok<GetTypeHierarchyResponse>, CustomResults.Problem);
        })
        .WithName("GetTypeHierarchy")
        .WithTags(Tags.Symbols)
        .WithSummary("Get inheritance hierarchy and interface implementations")
        .WithDescription("Gets the inheritance hierarchy for a type, including base types, derived types, and interface relationships")
        .Produces<GetTypeHierarchyResponse>(200)
        .Produces(400)
        .Produces(404)
        .Produces(500);
    }
}