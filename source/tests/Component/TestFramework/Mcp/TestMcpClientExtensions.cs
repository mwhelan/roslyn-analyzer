using ModelContextProtocol.Client;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

/// <summary>
/// Extension methods for IMcpClient to provide test-friendly API similar to TestHttpClientExtensions
/// </summary>
public static class TestMcpClientExtensions
{
    /// <summary>
    /// Call an MCP tool and return a strongly-typed response
    /// </summary>
    public static async Task<TestMcpResponse<TResponse>> CallTool<TResponse>(
        this IMcpClient client,
        string toolName,
        Dictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse<TResponse>(result);
    }

    /// <summary>
    /// Call an MCP tool and return an untyped response
    /// </summary>
    public static async Task<TestMcpResponse> CallTool(
        this IMcpClient client,
        string toolName,
        Dictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse(result);
    }

    /// <summary>
    /// List all available MCP tools
    /// </summary>
    public static async Task<List<McpClientTool>> ListTools(
        this IMcpClient client,
        CancellationToken cancellationToken = default)
    {
        return (await client.ListToolsAsync(cancellationToken: cancellationToken)).ToList();
    }

    /// <summary>
    /// Check if a specific tool is available
    /// </summary>
    public static async Task<bool> HasTool(
        this IMcpClient client,
        string toolName,
        CancellationToken cancellationToken = default)
    {
        var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
        return tools.Any(t => t.Name == toolName);
    }

    /// <summary>
    /// Get a specific tool by name
    /// </summary>
    public static async Task<McpClientTool?> GetTool(
        this IMcpClient client,
        string toolName,
        CancellationToken cancellationToken = default)
    {
        var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
        return tools.FirstOrDefault(t => t.Name == toolName);
    }
}
