using System;
using System.Net;
using System.Net.Http;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Compute;
using YellowDog.Client.Model;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Compute;

public class ComputeClientImplTests
{
    private static (ComputeClientImpl Client, FakeHttpMessageHandler Handler) CreateClient(FakeHttpMessageHandler? handler = null)
    {
        handler ??= FakeHttpMessageHandler.ReturningJson(
                HttpStatusCode.OK,
                """{"namespace":"ns","name":"req-1","provisionStrategy":{"type":"co.yellowdog.platform.model.SingleSourceProvisionStrategy","sources":[]}}""");

        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "compute",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);

        return (new ComputeClientImpl(webClient), handler);
    }

    [Fact]
    public void AddComputeRequirement_PostsToRequirementsPath()
    {
        (ComputeClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.AddComputeRequirement(new ComputeRequirement
        {
            Namespace = "ns",
            Name = "req-1",
            ProvisionStrategy = new SingleSourceProvisionStrategy { Sources = [] }
        });

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/compute/requirements", request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public void StartComputeRequirement_PutsToTransitionPathWithRunningStatus()
    {
        (ComputeClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.StartComputeRequirement("req-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("/compute/requirements/req-1/transition/RUNNING", request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public void UpdateComputeRequirement_WithReprovision_AppendsLowercaseBooleanQueryParameter()
    {
        (ComputeClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.UpdateComputeRequirement(new ComputeRequirement
        {
            Id = "req-1",
            Namespace = "ns",
            Name = "req-1",
            ProvisionStrategy = new SingleSourceProvisionStrategy { Sources = [] }
        }, reprovision: true);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("reprovision=true", request.RequestUri!.Query.TrimStart('?'));
    }

    [Fact]
    public void UpdateComputeRequirementAutoShutdown_PutsWithoutBody()
    {
        (ComputeClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.UpdateComputeRequirementAutoShutdown("req-1");

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("/compute/requirements/req-1/autoShutdown", request.RequestUri!.AbsolutePath);
        Assert.Null(request.Content);
    }

    [Fact]
    public void UpdateComputeRequirementAutoShutdown_PutsAutoShutdownBody()
    {
        (ComputeClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        client.UpdateComputeRequirementAutoShutdown("req-1", new AutoShutdown { Enabled = true, Timeout = TimeSpan.FromMinutes(5) });

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("/compute/requirements/req-1/autoShutdown", request.RequestUri!.AbsolutePath);
        Assert.NotNull(request.Content);
    }
}
