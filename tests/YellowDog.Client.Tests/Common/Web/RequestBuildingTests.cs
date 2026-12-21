using System.Net;
using System.Net.Http;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Common.Web;

public class RequestBuildingTests
{
    private static PlatformWebClient CreateClient(FakeHttpMessageHandler handler) =>
            PlatformWebClient.Create(
                    handler,
                    "https://api.yellowdog.example",
                    "account",
                    new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                    JsonOptionsFactory.Create(),
                    new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                    null,
                    null);

    [Fact]
    public void Get_BuildsExpectedPathAndQuery()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");
        using PlatformWebClient client = CreateClient(handler);

        client.Get(uri => uri.Path("users", "user-1").Param("includeDetails", true)).Request();

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/account/users/user-1", request.RequestUri!.AbsolutePath);
        Assert.Equal("?includeDetails=true", request.RequestUri!.Query);
    }

    [Fact]
    public void Get_WithEnumsInSearch_SendsTheirStringValues()
    {
        // given
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");
        using PlatformWebClient client = CreateClient(handler);
        TaskSearch search = new() { Statuses = [Model.TaskStatus.Completed, "ADDED_LATER"] };

        // when
        client.Get(uri => QueryParameters.AppendFrom(uri.Path("tasks"), search)).Request();

        // then
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("?statuses=COMPLETED&statuses=ADDED_LATER", request.RequestUri!.Query);
    }

    [Fact]
    public void Get_AttachesAuthenticationAndUserAgentHeaders()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");
        using PlatformWebClient client = CreateClient(handler);

        client.Get(uri => uri.Path("users")).Request();

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("yd-key", request.Headers.Authorization!.Scheme);
        Assert.Equal("key-id:key-secret", request.Headers.Authorization!.Parameter);
        Assert.StartsWith("yd/1.1.0 yellowdog-sdk-csharp-tests/0.0.0 dotnet/", request.Headers.UserAgent.ToString());
    }

    [Fact]
    public void Get_WithoutAuthentication_OmitsAuthorizationHeader()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");
        using PlatformWebClient client = CreateClient(handler);

        client.Get(uri => uri.Path("users")).WithoutAuthentication().Request();

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Null(request.Headers.Authorization);
    }

    [Fact]
    public void Post_WithJsonBody_SerializesUsingCamelCaseAndSetsContentType()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");
        using PlatformWebClient client = CreateClient(handler);

        client.Post(uri => uri.Path("users")).WithJsonBody(new UserSearch { Name = "alice" }).Request();

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("application/json", request.Content!.Headers.ContentType!.MediaType);
        using StreamReader reader = new(request.Content!.ReadAsStream(TestContext.Current.CancellationToken));
        string body = reader.ReadToEnd();
        Assert.Contains("\"name\":\"alice\"", body);
    }

    [Fact]
    public void Request_DeserializesJsonResponseBody()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, """{"secret":"abc"}""");
        using PlatformWebClient client = CreateClient(handler);

        WorkerPoolToken token = client.Get(uri => uri.Path("configured", "wp-1", "token")).Request<WorkerPoolToken>();

        Assert.Equal("abc", token.Secret);
    }
}
