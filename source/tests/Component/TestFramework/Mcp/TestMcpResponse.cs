using System.Text;
using ModelContextProtocol.Protocol;
using RoslynAnalyzer.SharedKernel.Extensions;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

/// <summary>
/// Strongly-typed MCP response wrapper, following the pattern of TestApiResponse<T>
/// </summary>
public class TestMcpResponse<T> : TestMcpResponse
{
    public TestMcpResponse(CallToolResult response) : base(response)
    {
        // For error responses, create a default instance instead of deserializing
        Data = response.IsError ? CreateDefaultInstance() : Deserialize(response);
    }

    public T Data { get; private set; }

    private static T CreateDefaultInstance()
    {
        try
        {
            return Activator.CreateInstance<T>();
        }
        catch
        {
            // For types without default constructors, return the default value
            return default!;
        }
    }

    private T Deserialize(CallToolResult response)
    {
        try
        {
            // Extract text content from MCP response
            var textContentBlock = response.Content?.OfType<TextContentBlock>().FirstOrDefault()
                ?? throw new InvalidOperationException("No text content in MCP response");

            var textContent = textContentBlock.Text;
            if (string.IsNullOrEmpty(textContent))
            {
                throw new InvalidOperationException("Empty text content in MCP response");
            }

            return textContent.FromJson<T>()!;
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
        Content = response.Content?.OfType<TextContentBlock>().Select(c => c.Text ?? "").ToList() ?? [];

        // Extract first text content for convenience (similar to Body in TestApiResponse)
        Body = Content.FirstOrDefault() ?? string.Empty;
    }

    public CallToolResult McpResponse { get; protected set; }
    public bool Success { get; protected set; }
    public List<string> Content { get; protected set; }
    public string Body { get; protected set; }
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
