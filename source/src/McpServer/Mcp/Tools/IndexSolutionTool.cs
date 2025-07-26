using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.InitializeIndex;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;
using Microsoft.Extensions.Logging;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class IndexSolutionTool
{
    private readonly ILogger<IndexSolutionTool> _logger;

    public IndexSolutionTool(ILogger<IndexSolutionTool> logger)
    {
        _logger = logger;
    }

    [McpServerTool, Description("Index a .NET solution for code analysis. This operation analyzes all code in the solution and may take 10-60 seconds depending on solution size.")]
    public async Task<IEnumerable<ContentBlock>> IndexSolution(
        ICommandHandler<InitializeIndexCommand, InitializeIndexResponse> handler,
        [Description("Full path to the .NET solution file (.sln) to index")] string solutionPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting solution indexing for: {SolutionPath}", solutionPath);

            // Create and execute the command
            var command = new InitializeIndexCommand(solutionPath);
            var result = await handler.Handle(command, cancellationToken);

            if (result.IsFailure)
            {
                _logger.LogError("Solution indexing failed: {Error}", result.Error.Description);
                return McpContent.Error(result.Error);
            }

            var response = result.Value;
            var duration = response.Duration;
            
            _logger.LogInformation("Solution indexing completed successfully. Symbols: {Symbols}, Duration: {Duration}s",
                response.SymbolsIndexed, duration.TotalSeconds);

            // Return comprehensive result
            var resultText = $"""
                Solution indexed successfully!
                
                Path: {solutionPath}
                Symbols Indexed: {response.SymbolsIndexed:N0}
                References Indexed: {response.ReferencesIndexed:N0}  
                Relationships Indexed: {response.RelationshipsIndexed:N0}
                Duration: {duration.TotalSeconds:F1} seconds
                
                The solution is now ready for code analysis queries.
                """;

            return McpContent.Text(resultText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during solution indexing");
            return McpContent.Error($"Unexpected error: {ex.Message}");
        }
    }
}