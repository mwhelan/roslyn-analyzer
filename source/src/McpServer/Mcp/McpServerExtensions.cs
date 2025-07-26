using ModelContextProtocol.AspNetCore;
using RoslynAnalyzer.McpServer.Mcp.Tools;

namespace RoslynAnalyzer.McpServer.Mcp;

public static class McpServerExtensions
{
    public static IServiceCollection AddRoslynMcpServer(this IServiceCollection services)
    {
        // Add MCP server services with tools and HTTP transport
        services.AddMcpServer()
            .WithHttpTransport()
            .WithTools<IndexSolutionTool>()
            .WithTools<FindReferencesTool>()
            .WithTools<GetCallGraphTool>()
            .WithTools<GetTypeHierarchyTool>()
            .WithTools<AnalyzeDependenciesTool>()
            .WithTools<FindImplementationsTool>();

        return services;
    }

    public static IApplicationBuilder MapRoslynMcpServer(this WebApplication app)
    {
        // Map MCP endpoints
        app.MapMcp();

        return app;
    }
}
