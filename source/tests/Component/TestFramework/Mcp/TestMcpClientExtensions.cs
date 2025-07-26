using System.Reflection;
using ModelContextProtocol.Client;
using RoslynAnalyzer.SharedKernel.Extensions;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

/// <summary>
/// Extension methods for IMcpClient to provide test-friendly API similar to TestHttpClientExtensions
/// </summary>
public static class TestMcpClientExtensions
{
    /// <summary>
    /// Call an MCP tool with a single parameter and return a strongly-typed response.
    /// Example: CallTool<Response>(McpTools.FindReferences, "symbolName", "CustomerService")
    /// </summary>
    public static async Task<TestMcpResponse<TResponse>> CallTool<TResponse>(
        this IMcpClient client,
        string toolName,
        string paramName,
        object? paramValue,
        CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?> { [paramName] = paramValue };
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse<TResponse>(result);
    }

    /// <summary>
    /// Call an MCP tool with multiple parameters using an anonymous object and return a strongly-typed response.
    /// Example: CallTool<Response>(McpTools.FindReferences, new { symbolName = "Customer", symbolKind = "Class" })
    /// </summary>
    public static async Task<TestMcpResponse<TResponse>> CallTool<TResponse>(
        this IMcpClient client,
        string toolName,
        object parameters,
        CancellationToken cancellationToken = default)
    {
        var arguments = ConvertToArguments(parameters);
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse<TResponse>(result);
    }

    /// <summary>
    /// Call an MCP tool with a single parameter and return an untyped response.
    /// Useful for error testing where response structure may vary.
    /// </summary>
    public static async Task<TestMcpResponse> CallTool(
        this IMcpClient client,
        string toolName,
        string paramName,
        object? paramValue,
        CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?> { [paramName] = paramValue };
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse(result);
    }

    /// <summary>
    /// Call an MCP tool with multiple parameters using an anonymous object and return an untyped response.
    /// Useful for error testing where response structure may vary.
    /// </summary>
    public static async Task<TestMcpResponse> CallTool(
        this IMcpClient client,
        string toolName,
        object parameters,
        CancellationToken cancellationToken = default)
    {
        var arguments = ConvertToArguments(parameters);
        var result = await client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        return new TestMcpResponse(result);
    }

    /// <summary>
    /// Legacy overload for backwards compatibility - consider using simpler overloads above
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
    /// Legacy overload for backwards compatibility - consider using simpler overloads above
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

    /// <summary>
    /// Converts an anonymous object to a Dictionary of arguments suitable for MCP tool calls.
    /// Handles camelCase conversion of property names to match MCP parameter names.
    /// </summary>
    private static Dictionary<string, object?> ConvertToArguments(object parameters)
    {
        var arguments = new Dictionary<string, object?>();
        
        foreach (var property in parameters.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // Convert property name to camelCase to match MCP parameter conventions
            var paramName = char.ToLowerInvariant(property.Name[0]) + property.Name[1..];
            var value = property.GetValue(parameters);
            arguments[paramName] = value;
        }
        
        return arguments;
    }
}
