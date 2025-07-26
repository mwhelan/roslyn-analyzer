using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class FindImplementationsTool
{
    [McpServerTool, Description("Find all implementations of an interface or abstract class")]
    public async Task<IEnumerable<ContentBlock>> FindImplementations(
        IQueryHandler<FindImplementationsQuery, FindImplementationsResponse> handler,
        [Description("The name of the interface or abstract class to find implementations for")] string interfaceName,
        [Description("Optional: Include abstract class implementations (default: false)")] bool includeAbstractClasses = false,
        CancellationToken cancellationToken = default)
    {
        var query = new FindImplementationsQuery(interfaceName, includeAbstractClasses);
        var result = await handler.Handle(query, cancellationToken);
        return result.ToMcpContent();
    }
}