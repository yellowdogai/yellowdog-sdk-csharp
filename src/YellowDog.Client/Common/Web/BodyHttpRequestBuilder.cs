using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// A PUT/POST request builder that can carry a JSON body.
/// </summary>
internal sealed class BodyHttpRequestBuilder : HttpRequestBuilder
{
    private byte[]? bodyBytes;

    internal BodyHttpRequestBuilder(PlatformWebClient client, HttpMethod method, Action<RequestUriBuilder> uri)
        : base(client, method, uri)
    {
    }

    /// <summary>
    /// Serializes <paramref name="body"/> as the request's JSON content, using its declared
    /// type <typeparamref name="T"/> (not its runtime type) - important when <typeparamref name="T"/>
    /// is a polymorphic base type/interface, since System.Text.Json only emits the type
    /// discriminator when serializing as the type that actually carries [JsonPolymorphic].
    /// </summary>
    public BodyHttpRequestBuilder WithJsonBody<T>(T body)
    {
        bodyBytes = JsonSerializer.SerializeToUtf8Bytes(body, JsonOptions);
        return this;
    }

    protected override HttpContent? BuildContent()
    {
        if (bodyBytes == null)
        {
            return null;
        }

        ByteArrayContent content = new(bodyBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }
}
