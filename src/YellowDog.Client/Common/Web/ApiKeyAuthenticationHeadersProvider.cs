using System;
using System.Net.Http;
using System.Net.Http.Headers;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Authenticates requests using a YellowDog API key, via an "Authorization: yd-key {id}:{secret}"
/// header - YellowDog's own scheme, not OAuth2/bearer.
/// </summary>
internal sealed class ApiKeyAuthenticationHeadersProvider : IAuthenticationHeadersProvider
{
    private const string ApiKeyAuthHeaderType = "yd-key";

    private readonly AuthenticationHeaderValue header;

    public ApiKeyAuthenticationHeadersProvider(ApiKey apiKey)
    {
        ArgumentNullException.ThrowIfNull(apiKey);
        if (string.IsNullOrWhiteSpace(apiKey.Id) || string.IsNullOrWhiteSpace(apiKey.Secret))
        {
            throw new ArgumentException("The API key must have an ID and a secret.", nameof(apiKey));
        }
        header = new AuthenticationHeaderValue(ApiKeyAuthHeaderType, $"{apiKey.Id}:{apiKey.Secret}");
    }

    public void AddHeaders(HttpRequestMessage request)
    {
        request.Headers.Authorization = header;
    }
}
