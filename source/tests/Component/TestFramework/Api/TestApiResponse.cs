using System.Net;
using System.Text;
using Newtonsoft.Json;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Api;

public class TestApiResponse<T> : TestApiResponse
{
    public TestApiResponse(HttpStatusCode statusCode, string body)
        : this(Build(statusCode, body))
    {
    }

    public TestApiResponse(HttpResponseMessage message)
        : base(message)
    {
        Data = Deserialize(Body);
    }

    public T Data { get; private set; }

    private T Deserialize(string body)
    {
        try
        {
            return JsonConvert.DeserializeObject<T>(body)!;
        }
        catch (Exception exception)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Failed to deserialize response body to {typeof(T).Name}");
            sb.AppendLine($"Body: {body}");
            sb.AppendLine($"Status Code: {StatusCode}");
            sb.AppendLine($"Exception: {exception.Message}");
            throw new Exception(sb.ToString());
        }
    }

    private static HttpResponseMessage Build(HttpStatusCode statusCode, string body)
    {
        return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}

public class TestApiResponse
{
    public TestApiResponse(HttpResponseMessage message)
    {
        StatusCode = message.StatusCode;
        Body = message.Content.ReadAsStringAsync().Result;
        HttpResponse = message;
    }

    public HttpStatusCode StatusCode { get; protected set; }
    public string Body { get; protected set; }

    public virtual bool Success => StatusCode == HttpStatusCode.OK;

    public HttpResponseMessage HttpResponse { get; protected set; }
}

public class TestApiResponseException : Exception
{
    public TestApiResponseException(string message, Exception inner) : base(message, inner)
    {
    }
}
