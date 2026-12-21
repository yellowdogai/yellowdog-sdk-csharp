using System.Net;
using System.Net.Http;

using YellowDog.Client.Account;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Account;

public class AccountClientImplTests
{
    private static (AccountClientImpl Client, FakeHttpMessageHandler Handler) CreateClient()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");

        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "account",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);

        return (new AccountClientImpl(webClient), handler);
    }

    [Fact]
    public void GetUser_RequestsExpectedPath()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(
                HttpStatusCode.OK,
                """{"type":"co.yellowdog.platform.model.InternalUser","id":"user-1","name":"Alice","username":"alice"}""");
        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "account",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);
        AccountClientImpl client = new(webClient);

        client.GetUser("user-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/account/users/user-1", request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public void GetUsers_AppendsSearchAndSliceQueryParameters()
    {
        (AccountClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.GetUsers(new UserSearch { Name = "alice" }).Slice(new SliceReference { SliceId = "next-page" });

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("/account/users", request.RequestUri!.AbsolutePath);
        Assert.Contains("name=alice", request.RequestUri!.Query);
        Assert.Contains("sliceId=next-page", request.RequestUri!.Query);
    }

    [Fact]
    public void RegenerateApplicationApiKey_IsAPostWithNoBody()
    {
        (AccountClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.RegenerateApplicationApiKey("app-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/account/applications/app-1/key", request.RequestUri!.AbsolutePath);
    }
}
