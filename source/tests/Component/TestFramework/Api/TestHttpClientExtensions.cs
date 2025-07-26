using RoslynAnalyzer.SharedKernel.Extensions;

namespace Tests.Component.RoslynAnalyzer.TestFramework.Api;

public static class TestHttpClientExtensions
{
    public static async Task<TestApiResponse> Get(this HttpClient client, string requestUri)
    {
        var response = await client.GetAsync(requestUri);
        return new TestApiResponse(response);
    }

    public static async Task<TestApiResponse<TResponse>> Get<TResponse>(this HttpClient client, string requestUri)
    {
        var response = await client.GetAsync(requestUri);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse<TResponse>> Post<TResponse>(this HttpClient client, string requestUri,
        object? resource)
    {
        var content = resource?.ToJsonContent();
        var response = await client.PostAsync(requestUri, content);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse> Post(this HttpClient client, string requestUri, object? resource)
    {
        var content = resource?.ToJsonContent();
        var response = await client.PostAsync(requestUri, content);
        return new TestApiResponse(response);
    }

    public static async Task<TestApiResponse<TResponse>> PostForm<TResponse>(this HttpClient client, string requestUri,
        List<KeyValuePair<string, string>> formData)
    {
        var content = new FormUrlEncodedContent(formData);
        var response = await client.PostAsync(requestUri, content);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse> PostForm(this HttpClient client, string requestUri,
        List<KeyValuePair<string, string>> formData)
    {
        var content = new FormUrlEncodedContent(formData);
        var response = await client.PostAsync(requestUri, content);
        return new TestApiResponse(response);
    }

    public static async Task<TestApiResponse<TResponse>> Put<TResponse>(this HttpClient client, string requestUri,
        object resource)
    {
        var content = resource.ToJsonContent();
        var response = await client.PutAsync(requestUri, content);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse> Put(this HttpClient client, string requestUri, object resource)
    {
        var content = resource.ToJsonContent();
        var response = await client.PutAsync(requestUri, content);
        return new TestApiResponse(response);
    }

    public static async Task<TestApiResponse> Delete(this HttpClient client, string? requestUri)
    {
        var response = await client.DeleteAsync(requestUri);
        return new TestApiResponse(response);
    }

    public static async Task<TestApiResponse<TResponse>> Delete<TResponse>(this HttpClient client, string requestUri)
    {
        var response = await client.DeleteAsync(requestUri);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse<TResponse>> Send<TResponse>(this HttpClient client,
        HttpRequestMessage request)
    {
        var response = await client.SendAsync(request);
        return new TestApiResponse<TResponse>(response);
    }

    public static async Task<TestApiResponse> Send(this HttpClient client, HttpRequestMessage request)
    {
        var response = await client.SendAsync(request);
        return new TestApiResponse(response);
    }
}
