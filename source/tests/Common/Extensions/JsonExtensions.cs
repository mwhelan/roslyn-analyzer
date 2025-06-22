using System.Text;
using System.Text.Json;

namespace Tests.Common.RoslynAnalyzer.Extensions;

public static class JsonExtensions
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new() { PropertyNameCaseInsensitive = true };

    public static string ToJson(this object entity)
    {
        return JsonSerializer.Serialize(entity);
    }

    public static StringContent ToJsonContent(this string entity)
    {
        return new StringContent(entity, Encoding.UTF8, "application/json");
    }

    public static StringContent ToJsonContent(this object entity)
    {
        var payload = entity.ToJson();
        return new StringContent(payload, Encoding.UTF8, "application/json");
    }

    public static T? FromJson<T>(this string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonSerializerOptions);
    }
}
