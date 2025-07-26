using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class GetTypeHierarchyTool
{
    [McpServerTool, Description("Get type hierarchy showing inheritance and interface relationships")]
    public async Task<IEnumerable<ContentBlock>> GetTypeHierarchy(
        IQueryHandler<GetTypeHierarchyQuery, GetTypeHierarchyResponse> handler,
        [Description("The name of the type to analyze")] string typeName,
        [Description("Optional: Direction of hierarchy analysis (BaseTypes, DerivedTypes, Both)")] string? direction = null,
        [Description("Optional: Include interface relationships (default: false)")] bool includeInterfaces = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTypeHierarchyQuery(typeName, direction, includeInterfaces);
        var result = await handler.Handle(query, cancellationToken);
        return result.ToMcpContent();
    }
}