using System.Net;
using System.Net.Http;

using YellowDog.Client.Account;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Account;

public class KeyringClientImplTests
{
    private static (KeyringClientImpl Client, FakeHttpMessageHandler Handler) CreateClient()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");

        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "keyrings",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);

        return (new KeyringClientImpl(webClient), handler);
    }

    [Fact]
    public void GetKeyring_RequestsExpectedPath()
    {
        (KeyringClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.GetKeyring("keyring-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/keyrings/keyring-1", request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public void UpdateKeyring_PutsRequestBody()
    {
        (KeyringClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.UpdateKeyring("keyring-1", new UpdateKeyringRequest());

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("/keyrings/keyring-1", request.RequestUri!.AbsolutePath);
        Assert.NotNull(request.Content);
    }

    [Fact]
    public void GetKeyrings_AppendsSearchSliceAndSlicedParameters()
    {
        (KeyringClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.GetKeyrings(new KeyringSearch { Name = "kr" }).Slice(new SliceReference { SliceId = "next-page" });

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("/keyrings/", request.RequestUri!.AbsolutePath);
        Assert.Contains("name=kr", request.RequestUri!.Query);
        Assert.Contains("sliceId=next-page", request.RequestUri!.Query);
        Assert.Contains("sliced=true", request.RequestUri!.Query);
    }

    [Fact]
    public void RevokeApplicationAccessToKeyring_DeletesApplicationAccess()
    {
        (KeyringClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.RevokeApplicationAccessToKeyring("keyring-1", "app-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("/keyrings/keyring-1/access/applications/app-1", request.RequestUri!.AbsolutePath);
    }
}
