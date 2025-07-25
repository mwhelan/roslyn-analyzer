using System.Text.Json;
using ModelContextProtocol.Protocol;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Mcp.Infrastructure;

/// <summary>
/// Static factory for creating MCP ContentBlock arrays with consistent formatting and error handling.
/// Provides a clean API that mirrors the Results.Ok/CustomResults.Problem pattern from endpoints.
/// </summary>
public static class McpContent
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    /// <summary>
    /// Creates a successful JSON response content block from any object.
    /// Equivalent to Results.Ok() in HTTP endpoints.
    /// </summary>
    public static ContentBlock[] Json<T>(T data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        return [new TextContentBlock { Text = json }];
    }

    /// <summary>
    /// Creates an error content block from a Result failure.
    /// Equivalent to CustomResults.Problem() in HTTP endpoints.
    /// </summary>
    public static ContentBlock[] Error(Error error)
    {
        var errorResponse = new
        {
            error = new
            {
                code = error.Code,
                message = error.Description,
                type = error.Type.ToString().ToUpperInvariant()
            }
        };

        var json = JsonSerializer.Serialize(errorResponse, JsonOptions);
        return [new TextContentBlock { Text = json }];
    }

    /// <summary>
    /// Creates a simple text content block.
    /// For basic string responses.
    /// </summary>
    public static ContentBlock[] Text(string text)
    {
        return [new TextContentBlock { Text = text }];
    }

    /// <summary>
    /// Creates an error content block from an exception.
    /// For unexpected errors that don't use the Result pattern.
    /// </summary>
    public static ContentBlock[] Error(string message, string? code = null)
    {
        var errorResponse = new
        {
            error = new
            {
                code = code ?? "UnexpectedError",
                message,
                type = "problem"
            }
        };

        var json = JsonSerializer.Serialize(errorResponse, JsonOptions);
        return [new TextContentBlock { Text = json }];
    }
}