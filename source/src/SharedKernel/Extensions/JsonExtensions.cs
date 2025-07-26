using System.Text;
using System.Text.Json;

namespace RoslynAnalyzer.SharedKernel.Extensions;

/// <summary>
/// Centralized JSON serialization extensions with consistent settings across the application.
/// Provides a single source of truth for JSON serialization strategy.
/// </summary>
public static class JsonExtensions
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    /// <summary>
    /// Serializes an object to JSON string using default camelCase options.
    /// </summary>
    /// <param name="entity">The object to serialize</param>
    /// <param name="options">Optional custom serializer options. If null, uses default camelCase options.</param>
    public static string ToJson(this object entity, JsonSerializerOptions? options = null)
        => JsonSerializer.Serialize(entity, options ?? DefaultOptions);

    /// <summary>
    /// Creates StringContent from a JSON string with proper content type.
    /// </summary>
    /// <param name="entity">The JSON string</param>
    public static StringContent ToJsonContent(this string entity)
        => new(entity, Encoding.UTF8, "application/json");

    /// <summary>
    /// Serializes an object to JSON and creates StringContent with proper content type.
    /// </summary>
    /// <param name="entity">The object to serialize</param>
    /// <param name="options">Optional custom serializer options. If null, uses default camelCase options.</param>
    public static StringContent ToJsonContent(this object entity, JsonSerializerOptions? options = null)
        => entity.ToJson(options).ToJsonContent();

    /// <summary>
    /// Deserializes a JSON string to the specified type using default case-insensitive options.
    /// </summary>
    /// <typeparam name="T">The type to deserialize to</typeparam>
    /// <param name="json">The JSON string to deserialize</param>
    /// <param name="options">Optional custom serializer options. If null, uses default case-insensitive options.</param>
    public static T? FromJson<T>(this string json, JsonSerializerOptions? options = null)
        => JsonSerializer.Deserialize<T>(json, options ?? DefaultOptions);
}