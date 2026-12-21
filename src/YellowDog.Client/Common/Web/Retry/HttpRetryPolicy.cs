using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using YellowDog.Client.Common.Web.Errors;
using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web.Retry;

/// <summary>
/// Retries a failing request with exponential backoff ("Full Jitter"), driven by a <see cref="RetryProperties"/>.
/// A request is sent at most <c>maxAttempts + 1</c> times. Only 5xx and 429 responses, connection failures and
/// timeouts are retried. A method that isn't idempotent, such as POST, isn't retried once it may have been sent, so a
/// slow create isn't duplicated.
/// </summary>
internal sealed class HttpRetryPolicy
{
    private readonly int maxAttempts;

    private readonly TimeSpan initialInterval;

    private readonly TimeSpan maxInterval;

    public HttpRetryPolicy(int maxAttempts, TimeSpan initialInterval, TimeSpan maxInterval)
    {
        this.maxAttempts = maxAttempts;
        this.initialInterval = initialInterval;
        this.maxInterval = maxInterval;
    }

    public static HttpRetryPolicy From(RetryProperties properties)
    {
        return new HttpRetryPolicy(properties.MaxAttempts, properties.InitialInterval, properties.MaxInterval);
    }

    public T Execute<T>(HttpMethod method, Func<T> attempt)
    {
        int retriesMade = 0;
        while (true)
        {
            try
            {
                return attempt();
            }
            catch (Exception ex) when (retriesMade < maxAttempts && IsRetryable(ex, method))
            {
                TimeSpan delay = BackoffCalculator.NextDelay(retriesMade, initialInterval, maxInterval, Random.Shared);
                if (delay > TimeSpan.Zero)
                {
                    Thread.Sleep(delay);
                }
                retriesMade++;
            }
        }
    }

    private static bool IsRetryable(Exception ex, HttpMethod method)
    {
        return ex switch
        {
            ServiceClientException serviceError => (int)serviceError.HttpStatusCode is 429 or (>= 500 and < 600),
            HttpRequestException requestError => IsIdempotent(method) || WasNotSent(requestError),
            // HttpClient's timeout. A caller's own cancellation has no inner TimeoutException, and isn't retried.
            TaskCanceledException { InnerException: TimeoutException } => IsIdempotent(method),
            _ => false
        };
    }

    private static bool IsIdempotent(HttpMethod method)
    {
        return method == HttpMethod.Get
                || method == HttpMethod.Head
                || method == HttpMethod.Put
                || method == HttpMethod.Delete
                || method == HttpMethod.Options;
    }

    // These fail before a connection exists, so the request can't have reached the platform. A connect timeout is a
    // ConnectionError too, as PlatformWebClient times connects itself.
    private static bool WasNotSent(HttpRequestException ex)
    {
        return ex.HttpRequestError is HttpRequestError.NameResolutionError
                or HttpRequestError.ConnectionError
                or HttpRequestError.SecureConnectionError
                or HttpRequestError.ProxyTunnelError;
    }
}
