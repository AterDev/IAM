using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;

namespace Perigon.AspNetCore.Utils;

public class SimpleHttp
{
    public HttpClient client = new();
    public int StatusCode { get; private set; }
    public string? ResponseContent { get; private set; }

    public SimpleHttp() { }

    /// <summary>Posts a statically described JSON request and reads a statically described response.</summary>
    public async Task<TResponse?> PostJsonAsync<TRequest, TResponse>(
        string url,
        TRequest data,
        JsonTypeInfo<TRequest> requestTypeInfo,
        JsonTypeInfo<TResponse> responseTypeInfo)
    {
        client.Timeout = TimeSpan.FromSeconds(5);
        using HttpResponseMessage res = await client.PostAsJsonAsync(url, data, requestTypeInfo);
        if (res.IsSuccessStatusCode)
        {
            return await res.Content.ReadFromJsonAsync(responseTypeInfo);
        }

        StatusCode = (int)res.StatusCode;
        ResponseContent = await res.Content.ReadAsStringAsync();
        return default;
    }
}
