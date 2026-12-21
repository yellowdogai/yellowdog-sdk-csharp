using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;
using YellowDog.Client.Scheduler;
using YellowDog.Client.Tests.Testing;

namespace YellowDog.Client.Tests.Scheduler;

public class WorkerPoolClientImplTests
{
    private const string WorkerPoolId = "ydid:wrkrpool:000000:abc";

    private static readonly NodeRunCommandAction EchoAction = new() { Path = "echo" };
    private static readonly NodeActionGroup Group = new() { Actions = [EchoAction] };
    private static readonly List<NodeActionGroup> Groups = [Group];
    private static readonly List<string> NodeIdFilterList = ["node-1"];
    private static readonly ConfiguredWorkerPool WorkerPool = new() { Id = WorkerPoolId };

    public static TheoryData<string, Action<IWorkerPoolClient>, List<string>?> AddNodeActionsCalls => new()
    {
        { "id, actions", client => client.AddNodeActions(WorkerPoolId, EchoAction), null },
        { "id, groups", client => client.AddNodeActions(WorkerPoolId, Group), null },
        { "id, group list", client => client.AddNodeActions(WorkerPoolId, Groups), null },
        { "id, group list, filter", client => client.AddNodeActions(WorkerPoolId, Groups, NodeIdFilterList),
            NodeIdFilterList },
        { "pool, actions", client => client.AddNodeActions(WorkerPool, EchoAction), null },
        { "pool, groups", client => client.AddNodeActions(WorkerPool, Group), null },
        { "pool, group list", client => client.AddNodeActions(WorkerPool, Groups), null },
        { "pool, group list, filter", client => client.AddNodeActions(WorkerPool, Groups, NodeIdFilterList),
            NodeIdFilterList },
    };

    private static (WorkerPoolClientImpl Client, FakeHttpMessageHandler Handler) CreateClient()
    {
        FakeHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));

        PlatformWebClient webClient = PlatformWebClient.Create(
                handler,
                "https://api.yellowdog.example",
                "workerPools",
                new ApiKeyAuthenticationHeadersProvider(new ApiKey { Id = "key-id", Secret = "key-secret" }),
                JsonOptionsFactory.Create(),
                new UserAgent(new Product("yellowdog-sdk-csharp-tests", "0.0.0")),
                null,
                null);

        return (new WorkerPoolClientImpl(webClient), handler);
    }

    [Theory]
    [MemberData(nameof(AddNodeActionsCalls))]
    public async System.Threading.Tasks.Task AddNodeActions_PostsActionsWithFilterListOnlyWhenGiven(
            string overload, Action<IWorkerPoolClient> addNodeActions, List<string>? expectedFilterList)
    {
        // given
        (WorkerPoolClientImpl client, FakeHttpMessageHandler handler) = CreateClient();

        // when
        addNodeActions(client);

        // then
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"/workerPools/{WorkerPoolId}/actions", Uri.UnescapeDataString(request.RequestUri!.AbsolutePath));
        JsonObject body = JsonNode.Parse(
                await request.Content!.ReadAsStringAsync(TestContext.Current.CancellationToken))!.AsObject();
        Assert.Equal("echo", (string?)body["actionGroups"]![0]!["actions"]![0]!["path"]);
        if (expectedFilterList is null)
        {
            Assert.False(body.ContainsKey("nodeIdFilterList"), overload);
        }
        else
        {
            Assert.Equal(expectedFilterList, body["nodeIdFilterList"]!.AsArray().Select(id => (string)id!).ToList());
        }
    }
}
