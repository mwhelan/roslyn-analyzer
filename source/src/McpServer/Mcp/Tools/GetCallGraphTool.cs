using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class GetCallGraphTool
{
    [McpServerTool, Description("Get method call graph showing callers and callees for a specific method")]
    public async Task<IEnumerable<ContentBlock>> GetCallGraph(
        IQueryHandler<GetCallGraphQuery, GetCallGraphResponse> handler,
        [Description("The name of the method to analyze")] string methodName,
        [Description("Optional: The class name containing the method")] string? className = null,
        [Description("Optional: Direction of call analysis (Callers, Callees, Both)")] string? direction = null,
        [Description("Optional: Maximum depth for call traversal (default: 10)")] int maxDepth = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCallGraphQuery(methodName, className, direction, maxDepth);
        var result = await handler.Handle(query, cancellationToken);
        return result.ToMcpContent();
    }
}