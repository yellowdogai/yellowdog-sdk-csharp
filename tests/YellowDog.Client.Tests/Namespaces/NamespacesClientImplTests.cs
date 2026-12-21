using System.Net;
using System.Net.Http;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;
using YellowDog.Client.Namespaces;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Namespaces;

public class NamespacesClientImplTests
{
    private static (NamespacesClientImpl Client, FakeHttpMessageHandler Handler) CreateClient()
    {
        FakeHttpMessageHandler handler = FakeHttpMessageHandler.ReturningJson(HttpStatusCode.OK, "{}");

        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "namespaces",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);

        return (new NamespacesClientImpl(webClient), handler);
    }

    [Fact]
    public void SaveNamespacePolicy_PutsThePolicyToItsNamespace()
    {
        // given
        (NamespacesClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        // when
        client.SaveNamespacePolicy(new NamespacePolicy { Namespace = "ns" });

        // then
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("/namespaces/ns/policy", request.RequestUri!.AbsolutePath);
        Assert.NotNull(request.Content);
    }
}
