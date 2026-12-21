using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;

using YellowDog.Client.Common.Web.Errors;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Fluent builder for a request with no body (GET/HEAD/DELETE). <see cref="BodyHttpRequestBuilder"/>
/// extends this for PUT/POST, which can carry a JSON body - keeping the two separate mirrors the
/// Java/Python SDKs and stops a body being attached to a verb that can't carry one.
/// </summary>
internal class HttpRequestBuilder
{
    private readonly PlatformWebClient client;

    private readonly HttpMethod method;

    private readonly RequestUriBuilder uriBuilder = new();

    private HttpRetryPolicy? retry;

    private bool useAuthentication = true;

    internal HttpRequestBuilder(PlatformWebClient client, HttpMethod method, Action<RequestUriBuilder> uri)
    {
        this.client = client;
        this.method = method;
        retry = client.Retry;
        uri(uriBuilder);
    }

    public HttpRequestBuilder WithoutRetry()
    {
        retry = null;
        return this;
    }

    public HttpRequestBuilder WithoutAuthentication()
    {
        useAuthentication = false;
        return this;
    }

    protected JsonSerializerOptions JsonOptions => client.JsonOptions;

    protected virtual HttpContent? BuildContent() => null;

    public void Request()
    {
        using HttpResponseMessage response = SendAndHandle();
    }

    public T Request<T>()
    {
        using HttpResponseMessage response = SendAndHandle();
        return ReadJson<T>(response)!;
    }

    /// <summary>
    /// Reads the response body as plain text rather than deserializing it as JSON - for the
    /// handful of endpoints that return a bare string (e.g. a created resource's ID).
    /// </summary>
    public string RequestString()
    {
        using HttpResponseMessage response = SendAndHandle();
        using Stream contentStream = response.Content.ReadAsStream();
        using StreamReader reader = new(contentStream);
        return reader.ReadToEnd();
    }

    public List<T> RequestList<T>()
    {
        using HttpResponseMessage response = SendAndHandle();
        return ReadJson<List<T>>(response) ?? [];
    }

    public Slice<T> RequestSlice<T>()
    {
        using HttpResponseMessage response = SendAndHandle();
        return ReadJson<Slice<T>>(response) ?? new Slice<T>();
    }

    private HttpResponseMessage SendAndHandle()
    {
        Func<HttpResponseMessage> attempt = () =>
        {
            HttpResponseMessage response = client.Send(BuildRequest());
            ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, client.JsonOptions);
            return response;
        };

        return retry != null ? retry.Execute(method, attempt) : attempt();
    }

    private HttpRequestMessage BuildRequest()
    {
        HttpRequestMessage request = new(method, uriBuilder.Build());

        if (useAuthentication)
        {
            client.AuthenticationHeadersProvider.AddHeaders(request);
        }
        client.UserAgent.AddHeader(request);

        HttpContent? content = BuildContent();
        if (content != null)
        {
            request.Content = content;
        }

        return request;
    }

    private T? ReadJson<T>(HttpResponseMessage response)
    {
        using Stream contentStream = response.Content.ReadAsStream();
        using MemoryStream buffer = new();
        contentStream.CopyTo(buffer);

        if (buffer.Length == 0)
        {
            return default;
        }

        buffer.Position = 0;
        return JsonSerializer.Deserialize<T>(buffer, client.JsonOptions);
    }
}
