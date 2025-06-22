using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class AnalyzeDependencies : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("symbols/dependencies", async (
            string target,
            string targetType,
            bool includeDependents,
            bool includeDependencies,
            IQueryHandler<AnalyzeDependenciesQuery, AnalyzeDependenciesResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new AnalyzeDependenciesQuery(target, targetType, includeDependents, includeDependencies);
            
            Result<AnalyzeDependenciesResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok<AnalyzeDependenciesResponse>, CustomResults.Problem);
        })
        .WithName("AnalyzeDependencies")
        .WithTags(Tags.Symbols)
        .WithSummary("Get all dependencies of a class or namespace")
        .WithDescription("Analyzes dependencies for a class, interface, enum, or namespace")
        .Produces<AnalyzeDependenciesResponse>(200)
        .Produces(400)
        .Produces(404)
        .Produces(500);
    }
}