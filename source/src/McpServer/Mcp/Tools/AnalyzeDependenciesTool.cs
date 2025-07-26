using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using RoslynAnalyzer.McpServer.Mcp.Infrastructure;

namespace RoslynAnalyzer.McpServer.Mcp.Tools;

[McpServerToolType]
public class AnalyzeDependenciesTool
{
    [McpServerTool, Description("Analyze dependencies and dependents for a specific type or project")]
    public async Task<IEnumerable<ContentBlock>> AnalyzeDependencies(
        IQueryHandler<AnalyzeDependenciesQuery, AnalyzeDependenciesResponse> handler,
        [Description("The target to analyze (type name or project name)")] string target,
        [Description("The type of target (Type, Project, Namespace)")] string targetType,
        [Description("Include what this target depends on (default: true)")] bool includeDependencies = true,
        [Description("Include what depends on this target (default: true)")] bool includeDependents = true,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyzeDependenciesQuery(target, targetType, includeDependents, includeDependencies);
        var result = await handler.Handle(query, cancellationToken);
        return result.ToMcpContent();
    }
}