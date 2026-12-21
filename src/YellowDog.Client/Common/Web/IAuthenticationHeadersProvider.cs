using System.Net.Http;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Attaches whatever headers are needed to authenticate a request against YellowDog Platform.
/// </summary>
internal interface IAuthenticationHeadersProvider
{
    void AddHeaders(HttpRequestMessage request);
}
