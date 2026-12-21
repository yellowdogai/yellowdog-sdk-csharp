using System;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using YellowDog.Client.Common.Web.Retry;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// A shared HTTP client for one YellowDog Platform service, scoped to that service's base URL.
/// Every request built from this client shares the same underlying <see cref="HttpClient"/>,
/// authentication, JSON options, user agent, and retry policy.
/// </summary>
internal sealed class PlatformWebClient : IDisposable
{
    private readonly HttpClient httpClient;

    internal IAuthenticationHeadersProvider AuthenticationHeadersProvider { get; }

    internal JsonSerializerOptions JsonOptions { get; }

    internal UserAgent UserAgent { get; }

    internal HttpRetryPolicy? Retry { get; }

    private PlatformWebClient(
            HttpClient httpClient,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy? retry
    )
    {
        this.httpClient = httpClient;
        AuthenticationHeadersProvider = authenticationHeadersProvider;
        JsonOptions = jsonOptions;
        UserAgent = userAgent;
        Retry = retry;
    }

    public static PlatformWebClient Create(
            string baseUrl,
            string servicePath,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy? retry,
            TimeSpan? connectionTimeout,
            TimeSpan? requestTimeout
    )
    {
        SocketsHttpHandler handler = new()
        {
            ConnectCallback = (context, cancellationToken) => Connect(context, connectionTimeout, cancellationToken)
        };

        return Create(
                handler,
                baseUrl,
                servicePath,
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                requestTimeout
        );
    }

    /// <summary>
    /// Overload allowing the underlying <see cref="HttpMessageHandler"/> to be substituted - used by
    /// unit tests to intercept requests without making real network calls.
    /// </summary>
    internal static PlatformWebClient Create(
            HttpMessageHandler handler,
            string baseUrl,
            string servicePath,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy? retry,
            TimeSpan? requestTimeout
    )
    {
        string normalizedBaseUrl = baseUrl.TrimEnd('/') + "/" + servicePath.Trim('/') + "/";

        HttpClient httpClient = new(handler)
        {
            BaseAddress = new Uri(normalizedBaseUrl),
            Timeout = requestTimeout ?? Timeout.InfiniteTimeSpan
        };

        return new PlatformWebClient(httpClient, authenticationHeadersProvider, jsonOptions, userAgent, retry);
    }

    /// <summary>
    /// Connects as <see cref="SocketsHttpHandler"/> does by default, but times the connect itself. Its own
    /// <see cref="SocketsHttpHandler.ConnectTimeout"/> throws the same exception as a request timeout, so the retry
    /// couldn't tell a POST that was never sent from one that may have been. This times only the TCP connect. The
    /// handler does the TLS handshake after it, within the request timeout.
    /// </summary>
    private static async ValueTask<Stream> Connect(
            SocketsHttpConnectionContext context,
            TimeSpan? connectionTimeout,
            CancellationToken cancellationToken
    )
    {
        using CancellationTokenSource timeoutSource =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (connectionTimeout is { } timeout)
        {
            timeoutSource.CancelAfter(timeout);
        }

        Socket socket = new(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(context.DnsEndPoint, timeoutSource.Token).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            socket.Dispose();
            // The handler wraps it in an HttpRequestException with HttpRequestError.ConnectionError.
            throw new TimeoutException($"Connecting timed out after {connectionTimeout}", ex);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public HttpRequestBuilder Get(Action<RequestUriBuilder> uri) => new(this, HttpMethod.Get, uri);

    public HttpRequestBuilder Head(Action<RequestUriBuilder> uri) => new(this, HttpMethod.Head, uri);

    public HttpRequestBuilder Delete(Action<RequestUriBuilder> uri) => new(this, HttpMethod.Delete, uri);

    public BodyHttpRequestBuilder Post(Action<RequestUriBuilder> uri) => new(this, HttpMethod.Post, uri);

    public BodyHttpRequestBuilder Put(Action<RequestUriBuilder> uri) => new(this, HttpMethod.Put, uri);

    internal HttpResponseMessage Send(HttpRequestMessage request) => httpClient.Send(request);

    public void Dispose() => httpClient.Dispose();
}
