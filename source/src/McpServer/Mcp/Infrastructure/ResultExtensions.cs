using ModelContextProtocol.Protocol;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Mcp.Infrastructure;

/// <summary>
/// Extension methods for Result<T> that provide clean MCP content generation.
/// Enables the beautiful result.ToMcpContent() pattern that mirrors result.Match() from endpoints.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Converts a Result<T> to MCP ContentBlock array.
    /// Success results are serialized as JSON, failures become error content blocks.
    /// 
    /// Usage: return result.ToMcpContent();
    /// </summary>
    public static ContentBlock[] ToMcpContent<T>(this Result<T> result)
    {
        return result.Match(
            success => McpContent.Json(success),
            failure => McpContent.Error(failure.Error)
        );
    }

    /// <summary>
    /// Converts a Result<T> to MCP ContentBlock array with custom success mapping.
    /// Allows transforming the success value before serialization.
    /// 
    /// Usage: return result.ToMcpContent(data => new { customFormat = data.Property });
    /// </summary>
    public static ContentBlock[] ToMcpContent<T, TResult>(this Result<T> result, Func<T, TResult> successMapper)
    {
        return result.Match(
            success => McpContent.Json(successMapper(success)),
            failure => McpContent.Error(failure.Error)
        );
    }

    /// <summary>
    /// Converts a Result<T> to MCP ContentBlock array with custom success and error mapping.
    /// Provides full control over both success and error content generation.
    /// 
    /// Usage: return result.ToMcpContent(
    ///     success => McpContent.Json(success),
    ///     error => McpContent.Text($"Custom error: {error.Description}")
    /// );
    /// </summary>
    public static ContentBlock[] ToMcpContent<T>(
        this Result<T> result,
        Func<T, ContentBlock[]> successMapper,
        Func<Result<T>, ContentBlock[]> errorMapper)
    {
        return result.Match(successMapper, errorMapper);
    }
}