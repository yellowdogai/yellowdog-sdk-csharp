using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace YellowDog.Client.Tests.Testing;

/// <summary>
/// Intercepts requests sent through an <see cref="HttpClient"/> without making real network
/// calls, so <c>PlatformWebClient</c> (and everything built on it) can be unit-tested.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> responder;

    public List<HttpRequestMessage> Requests { get; } = new();

    /// <summary>
    /// Runs before each response, such as to wait on the request's cancellation, as a server that never answers.
    /// </summary>
    public Action<CancellationToken>? OnSend { get; init; }

    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        this.responder = responder;
    }

    public static FakeHttpMessageHandler ReturningJson(HttpStatusCode statusCode, string json) =>
            new(_ => JsonResponse(statusCode, json));

    public static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) => new(statusCode)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        OnSend?.Invoke(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return responder(request);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Send(request, cancellationToken));
}
