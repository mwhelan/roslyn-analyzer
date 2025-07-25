using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class FindReferencesTool
{
    [McpServerTool, Description("Find all references to a symbol in the codebase")]
    public async Task<IEnumerable<ContentBlock>> FindReferences(
        IQueryHandler<FindReferencesQuery, FindReferencesResponse> handler,
        [Description("The name of the symbol to find references for")] string symbolName,
        [Description("Optional: The kind of symbol (Class, Method, Property, etc.)")] string? symbolKind = null,
        [Description("Optional: Limit search to a specific project")] string? projectScope = null,
        CancellationToken cancellationToken = default)
    {
        var query = new FindReferencesQuery(
            symbolName, 
            McpParameterParser.ParseSymbolKind(symbolKind), 
            projectScope);

        var result = await handler.Handle(query, cancellationToken);

        return result.ToMcpContent();
    }
}
