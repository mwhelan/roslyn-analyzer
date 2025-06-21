using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Symbols.InitializeIndex;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Symbols;

internal sealed class InitializeIndex : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("symbols/initialize", async (
            InitializeIndexRequest request,
            ICommandHandler<InitializeIndexCommand, InitializeIndexResponse> handler,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var command = new InitializeIndexCommand(request.SolutionPath);
                
                Result<InitializeIndexResponse> result = await handler.Handle(command, cancellationToken);

                return result.Match(Results.Ok<InitializeIndexResponse>, CustomResults.Problem);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem("Error initializing symbol index", ex.Message, 500);
            }
        })
        .WithName("InitializeIndex")
        .WithTags(Tags.Symbols)
        .WithSummary("Initialize or refresh the symbol index for a solution")
        .WithDescription("Analyzes a .NET solution and builds/updates the symbol index for fast querying")
        .Accepts<InitializeIndexRequest>("application/json")
        .Produces<InitializeIndexResponse>(200)
        .Produces(400)
        .Produces(500);
    }
}

/// <summary>
/// Request model for initializing the symbol index
/// </summary>
public sealed class InitializeIndexRequest
{
    /// <summary>
    /// Path to the .NET solution file to analyze
    /// </summary>
    public required string SolutionPath { get; init; }
}