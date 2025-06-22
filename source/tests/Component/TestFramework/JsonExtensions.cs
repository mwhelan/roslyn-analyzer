using System.Text;
using System.Text.Json;

namespace Tests.Component.RoslynAnalyzer.TestFramework;

public static class JsonExtensions
{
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
        return JsonSerializer.Deserialize<T>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }
}
