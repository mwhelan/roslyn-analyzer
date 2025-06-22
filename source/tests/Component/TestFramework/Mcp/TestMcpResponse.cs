using System.Text;
using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

/// <summary>
/// Strongly-typed MCP response wrapper, following the pattern of TestApiResponse<T>
/// </summary>
public class TestMcpResponse<T> : TestMcpResponse
{
    public TestMcpResponse(CallToolResult response) : base(response)
    {
        Data = Deserialize(response);
    }

    public T Data { get; private set; }

    private T Deserialize(CallToolResult response)
    {
        try
        {
            // Extract text content from MCP response
            var textContent = response.Content?.FirstOrDefault(c => c.Type == "text")?.ToString();
            if (string.IsNullOrEmpty(textContent))
            {
                throw new InvalidOperationException("No text content in MCP response");
            }

            return JsonSerializer.Deserialize<T>(textContent)!;
        }
        catch (Exception exception)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Failed to deserialize MCP response to {typeof(T).Name}");
            sb.AppendLine($"Content: {string.Join(", ", response.Content?.Select(c => c.ToString()) ?? [])}");
            sb.AppendLine($"IsError: {response.IsError}");
            sb.AppendLine($"Exception: {exception.Message}");
            throw new TestMcpResponseException(sb.ToString(), exception);
        }
    }
}

/// <summary>
/// Untyped MCP response wrapper, following the pattern of TestApiResponse
/// </summary>
public class TestMcpResponse
{
    public TestMcpResponse(CallToolResult response)
    {
        McpResponse = response;
        Success = !response.IsError;
        Content = response.Content?.Select(c => c.ToString() ?? "").ToList() ?? [];

        // Extract first text content for convenience (similar to Body in TestApiResponse)
        Body = Content.FirstOrDefault() ?? string.Empty;
    }

    public CallToolResult McpResponse { get; protected set; }
    public bool Success { get; protected set; }
    public List<string> Content { get; protected set; }
    public string Body { get; protected set; }

    /// <summary>
    /// Get the raw MCP response for advanced scenarios
    /// </summary>
    public CallToolResult GetRawResponse() => McpResponse;
}

/// <summary>
/// Exception thrown when MCP response deserialization fails
/// </summary>
public class TestMcpResponseException : Exception
{
    public TestMcpResponseException(string message, Exception inner) : base(message, inner)
    {
    }
}
