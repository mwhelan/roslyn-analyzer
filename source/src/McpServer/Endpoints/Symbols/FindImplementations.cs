using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class FindImplementations : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/implementations", async (
            string interfaceName,
            bool includeAbstractClasses,
            IQueryHandler<FindImplementationsQuery, FindImplementationsResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new FindImplementationsQuery(interfaceName, includeAbstractClasses);
            
            Result<FindImplementationsResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok<FindImplementationsResponse>, CustomResults.Problem);
        })
        .WithName("FindImplementations")
        .WithTags(Tags.Symbols)
        .WithSummary("Find all implementations of an interface or abstract class")
        .WithDescription("Finds all concrete implementations of an interface or abstract class")
        .Produces<FindImplementationsResponse>(200)
        .Produces(400)
        .Produces(404)
        .Produces(500);
    }
}