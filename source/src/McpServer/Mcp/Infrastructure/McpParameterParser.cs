using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.McpServer.Mcp.Infrastructure;

/// <summary>
/// Utility class for parsing and validating MCP tool parameters.
/// Encapsulates common parameter parsing logic to avoid repetition across tools.
/// </summary>
public static class McpParameterParser
{
    /// <summary>
    /// Parses a string symbol kind parameter to the SymbolKind enum.
    /// Returns null for invalid or empty values, allowing the handler to use default behavior.
    /// </summary>
    public static SymbolKind? ParseSymbolKind(string? symbolKind)
    {
        if (string.IsNullOrEmpty(symbolKind))
        {
            return null;
        }

        return Enum.TryParse<SymbolKind>(symbolKind, ignoreCase: true, out var kind) ? kind : null;
    }

    /// <summary>
    /// Validates that a required string parameter is not null or whitespace.
    /// Used for validation that will be handled by the application layer.
    /// </summary>
    public static bool IsValidRequiredString(string? value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Parses a boolean parameter from string representation.
    /// Handles common string representations of boolean values.
    /// </summary>
    public static bool ParseBoolean(string? value, bool defaultValue = false)
    {
        if (string.IsNullOrEmpty(value))
        {
            return defaultValue;
        }

        return bool.TryParse(value, out var result) ? result : defaultValue;
    }

    /// <summary>
    /// Parses an integer parameter from string representation.
    /// Returns the default value if parsing fails.
    /// </summary>
    public static int ParseInteger(string? value, int defaultValue = 0)
    {
        if (string.IsNullOrEmpty(value))
        {
            return defaultValue;
        }

        return int.TryParse(value, out var result) ? result : defaultValue;
    }
}