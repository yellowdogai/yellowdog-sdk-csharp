using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Errors;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Common.Web.Retry;

/// <summary>
/// Retry and timeouts, through <see cref="PlatformWebClient"/> and a real <see cref="HttpClient"/>.
/// </summary>
public class RequestRetryTests
{
    private static readonly HttpRetryPolicy Retry = new(3, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(5));

    private static PlatformWebClient CreateClient(HttpMessageHandler handler, TimeSpan? requestTimeout = null) =>
            PlatformWebClient.Create(
                    handler,
                    "https://api.yellowdog.example",
                    "work",
                    new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                    JsonOptionsFactory.Create(),
                    new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                    Retry,
                    requestTimeout);

    private static FakeHttpMessageHandler Returning(HttpStatusCode statusCode) =>
            FakeHttpMessageHandler.ReturningJson(statusCode, "{}");

    // Never answers, so HttpClient's timeout ends each send.
    private static FakeHttpMessageHandler NeverAnswering() => new(_ => throw new InvalidOperationException())
    {
        OnSend = cancellationToken => cancellationToken.WaitHandle.WaitOne()
    };

    [Fact]
    public void Request_OnServerError_SendsFourTimes()
    {
        // given
        FakeHttpMessageHandler handler = Returning(HttpStatusCode.ServiceUnavailable);
        using PlatformWebClient client = CreateClient(handler);

        // when
        Assert.Throws<ServerErrorException>(() => client.Get(uri => uri.Path("tasks")).Request());

        // then
        Assert.Equal(4, handler.Requests.Count);
    }

    [Fact]
    public void Request_OnUnauthorised_SendsOnce()
    {
        // given
        FakeHttpMessageHandler handler = Returning(HttpStatusCode.Unauthorized);
        using PlatformWebClient client = CreateClient(handler);

        // when
        Assert.Throws<NotAuthorisedException>(() => client.Get(uri => uri.Path("tasks")).Request());

        // then
        Assert.Single(handler.Requests);
    }

    [Fact]
    public void Request_WithoutRetry_SendsOnce()
    {
        // given
        FakeHttpMessageHandler handler = Returning(HttpStatusCode.ServiceUnavailable);
        using PlatformWebClient client = CreateClient(handler);

        // when
        Assert.Throws<ServerErrorException>(() => client.Get(uri => uri.Path("tasks")).WithoutRetry().Request());

        // then
        Assert.Single(handler.Requests);
    }

    [Fact]
    public void Request_PostAfterConnectionFailure_IsRetried()
    {
        // given
        int sends = 0;
        FakeHttpMessageHandler handler = new(_ => ++sends == 1
                ? throw new HttpRequestException(HttpRequestError.ConnectionError, "refused")
                : FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{}"));
        using PlatformWebClient client = CreateClient(handler);

        // when
        client.Post(uri => uri.Path("tasks")).WithJsonBody(new Keyring()).Request();

        // then
        Assert.Equal(2, sends);
    }

    [Fact]
    public void Request_GetAfterTimeout_IsRetried()
    {
        // given
        FakeHttpMessageHandler handler = NeverAnswering();
        using PlatformWebClient client = CreateClient(handler, TimeSpan.FromMilliseconds(50));

        // when
        TaskCanceledException error = Assert.Throws<TaskCanceledException>(
                () => client.Get(uri => uri.Path("tasks")).Request());

        // then
        Assert.IsType<TimeoutException>(error.InnerException);
        Assert.Equal(4, handler.Requests.Count);
    }

    [Fact]
    public void Request_PostAfterTimeout_IsNotRetried()
    {
        // given
        FakeHttpMessageHandler handler = NeverAnswering();
        using PlatformWebClient client = CreateClient(handler, TimeSpan.FromMilliseconds(50));

        // when
        Assert.Throws<TaskCanceledException>(
                () => client.Post(uri => uri.Path("tasks")).WithJsonBody(new Keyring()).Request());

        // then
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async System.Threading.Tasks.Task Request_ThroughTheSdksOwnHandler_ConnectsAndReadsTheResponse()
    {
        // given
        using TcpListener server = new(IPAddress.Loopback, 0);
        server.Start();
        System.Threading.Tasks.Task serving = AnswerOnce(server, "{\"name\":\"keyring-1\"}");
        using PlatformWebClient client = CreateSdkClient($"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}",
                TimeSpan.FromSeconds(5));

        // when
        Keyring keyring = client.Get(uri => uri.Path("keyrings")).WithoutRetry().Request<Keyring>();

        // then
        Assert.Equal("keyring-1", keyring.Name);
        await serving;
    }

    [Fact]
    public void Request_ThroughTheSdksOwnHandler_WhenConnectTimesOut_ThrowsAConnectionError()
    {
        // given
        // A listener whose backlog is full, which drops the client's SYN, so the connect hangs until the timeout.
        using Socket server = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        server.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        server.Listen(1);
        IPEndPoint endpoint = (IPEndPoint)server.LocalEndPoint!;
        List<Socket> backlog = FillBacklog(endpoint);
        using PlatformWebClient client = CreateSdkClient($"http://127.0.0.1:{endpoint.Port}",
                TimeSpan.FromMilliseconds(200));

        try
        {
            // when
            HttpRequestException error = Assert.Throws<HttpRequestException>(
                    () => client.Post(uri => uri.Path("keyrings")).WithoutRetry().Request());

            // then
            Assert.Equal(HttpRequestError.ConnectionError, error.HttpRequestError);
            Assert.IsType<TimeoutException>(error.InnerException);
        }
        finally
        {
            backlog.ForEach(socket => socket.Dispose());
        }
    }

    // Connects until a connect hangs, which it does once the listener's backlog is full.
    private static List<Socket> FillBacklog(IPEndPoint endpoint)
    {
        List<Socket> connected = [];
        while (connected.Count < 16)
        {
            Socket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            if (!socket.ConnectAsync(endpoint).Wait(TimeSpan.FromMilliseconds(200)))
            {
                socket.Dispose();
                return connected;
            }
            connected.Add(socket);
        }
        throw new InvalidOperationException("The listener's backlog never filled, so a connect can't be made to hang");
    }

    private static PlatformWebClient CreateSdkClient(string baseUrl, TimeSpan connectionTimeout) =>
            PlatformWebClient.Create(
                    baseUrl,
                    "account",
                    new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                    JsonOptionsFactory.Create(),
                    new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                    null,
                    connectionTimeout,
                    TimeSpan.FromSeconds(5));

    private static async System.Threading.Tasks.Task AnswerOnce(TcpListener server, string json)
    {
        using TcpClient connection = await server.AcceptTcpClientAsync();
        using NetworkStream stream = connection.GetStream();
        byte[] request = new byte[4096];
        _ = await stream.ReadAsync(request);
        byte[] response = Encoding.ASCII.GetBytes(
                "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\n" +
                $"Content-Length: {json.Length}\r\n\r\n{json}");
        await stream.WriteAsync(response);
    }
}
