using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Scheduler;

internal sealed class WorkerPoolClientImpl : IWorkerPoolClient
{
    private readonly PlatformWebClient webClient;

    internal WorkerPoolClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static WorkerPoolClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string schedulerServiceUrl = servicesSchema.ResolveUrl(s => s.SchedulerServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                schedulerServiceUrl,
                "workerPools",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new WorkerPoolClientImpl(webClient);
    }

    private static void CheckHasWorkerPoolId(Node node)
    {
        if (string.IsNullOrEmpty(node.WorkerPoolId))
        {
            throw new ArgumentException("Provided Node does not have workerPoolId");
        }
    }

    private static INodeAction WithListFilter(INodeAction action) => action switch
    {
        NodeCreateWorkersAction a => a with { NodeIdFilter = NodeIdFilter.List, NodeTypes = null },
        NodeRunCommandAction a => a with { NodeIdFilter = NodeIdFilter.List, NodeTypes = null },
        NodeWriteFileAction a => a with { NodeIdFilter = NodeIdFilter.List, NodeTypes = null },
        _ => throw new ArgumentException($"Unsupported node action type: {action.GetType()}")
    };

    public AddConfiguredWorkerPoolResponse AddConfiguredWorkerPool(AddConfiguredWorkerPoolRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Post(uri => uri.Path("configured")).WithJsonBody(request).Request<AddConfiguredWorkerPoolResponse>();
    }

    public WorkerPoolToken RefreshConfiguredWorkerPoolToken(ConfiguredWorkerPool workerPool)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return RefreshConfiguredWorkerPoolToken(workerPool.Id!, null);
    }

    public WorkerPoolToken RefreshConfiguredWorkerPoolToken(ConfiguredWorkerPool workerPool, TimeSpan tokenTtl)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return RefreshConfiguredWorkerPoolToken(workerPool.Id!, tokenTtl);
    }

    public WorkerPoolToken RefreshConfiguredWorkerPoolToken(string workerPoolId)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return RefreshConfiguredWorkerPoolToken(workerPoolId, null);
    }

    public WorkerPoolToken RefreshConfiguredWorkerPoolToken(string workerPoolId, TimeSpan tokenTtl)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return RefreshConfiguredWorkerPoolToken(workerPoolId, (TimeSpan?)tokenTtl);
    }

    private WorkerPoolToken RefreshConfiguredWorkerPoolToken(string workerPoolId, TimeSpan? tokenTtl) =>
            webClient.Post(uri => uri.Path("configured", workerPoolId, "token", "refresh")).WithJsonBody(tokenTtl).Request<WorkerPoolToken>();

    public WorkerPoolToken RegenerateConfiguredWorkerPoolToken(ConfiguredWorkerPool workerPool)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return RegenerateConfiguredWorkerPoolToken(workerPool.Id!, null);
    }

    public WorkerPoolToken RegenerateConfiguredWorkerPoolToken(ConfiguredWorkerPool workerPool, TimeSpan tokenTtl)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return RegenerateConfiguredWorkerPoolToken(workerPool.Id!, tokenTtl);
    }

    public WorkerPoolToken RegenerateConfiguredWorkerPoolToken(string workerPoolId)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return RegenerateConfiguredWorkerPoolToken(workerPoolId, null);
    }

    public WorkerPoolToken RegenerateConfiguredWorkerPoolToken(string workerPoolId, TimeSpan tokenTtl)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return RegenerateConfiguredWorkerPoolToken(workerPoolId, (TimeSpan?)tokenTtl);
    }

    private WorkerPoolToken RegenerateConfiguredWorkerPoolToken(string workerPoolId, TimeSpan? tokenTtl) =>
            webClient.Post(uri => uri.Path("configured", workerPoolId, "token", "regenerate")).WithJsonBody(tokenTtl).Request<WorkerPoolToken>();

    public WorkerPoolToken GetConfiguredWorkerPoolToken(ConfiguredWorkerPool workerPool)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return GetConfiguredWorkerPoolToken(workerPool.Id!);
    }

    public WorkerPoolToken GetConfiguredWorkerPoolToken(string workerPoolId)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return webClient.Get(uri => uri.Path("configured", workerPoolId, "token")).Request<WorkerPoolToken>();
    }

    public ProvisionedWorkerPool ProvisionWorkerPool(ComputeRequirementTemplateUsage computeRequirementTemplateUsage)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateUsage);
        return ProvisionWorkerPool(computeRequirementTemplateUsage, null);
    }

    public ProvisionedWorkerPool ProvisionWorkerPool(ComputeRequirementTemplateUsage computeRequirementTemplateUsage, ProvisionedWorkerPoolProperties? provisionedProperties)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateUsage);
        ProvisionTemplateWorkerPoolRequest request = new()
        {
            RequirementTemplateUsage = computeRequirementTemplateUsage,
            ProvisionedProperties = provisionedProperties
        };
        return webClient.Post(uri => uri.Path("provisioned", "template")).WithJsonBody(request).Request<ProvisionedWorkerPool>();
    }

    public ProvisionedWorkerPool ResizeWorkerPool(ProvisionedWorkerPool workerPool, int size)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return ResizeWorkerPool(workerPool.Id!, size);
    }

    public ProvisionedWorkerPool ResizeWorkerPool(string workerPoolId, int size)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return webClient.Put(uri => uri.Path("provisioned", workerPoolId).Param("size", size)).Request<ProvisionedWorkerPool>();
    }

    public void ShutdownWorkerPool(IWorkerPool workerPool)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        ShutdownWorkerPool(workerPool.Id!);
    }

    public void ShutdownWorkerPool(string workerPoolId)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        webClient.Delete(uri => uri.Path(workerPoolId)).Request();
    }

    public T GetWorkerPool<T>(T workerPool) where T : IWorkerPool
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ValidationUtils.CheckHasId(workerPool.Id);
        return GetWorkerPool<T>(workerPool.Id!, typeof(T));
    }

    public IWorkerPool GetWorkerPool(string workerPoolId)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        return GetWorkerPool<IWorkerPool>(workerPoolId, typeof(IWorkerPool));
    }

    public IWorkerPool GetWorkerPool(string @namespace, string name)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(name);
        return GetWorkerPool<IWorkerPool>(@namespace, name, typeof(IWorkerPool));
    }

    public T GetWorkerPool<T>(string workerPoolId, Type workerPoolClass) where T : IWorkerPool
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(workerPoolClass);
        return webClient.Get(uri => uri.Path(workerPoolId)).Request<T>();
    }

    public T GetWorkerPool<T>(string @namespace, string name, Type workerPoolClass) where T : IWorkerPool
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(workerPoolClass);
        return webClient.Get(uri => uri.Path(@namespace, name)).Request<T>();
    }

    public List<WorkerPoolSummary> FindAllWorkerPools() =>
            GetWorkerPools(new WorkerPoolSearch()).ListAll();

    public SearchClient<WorkerPoolSummary> GetWorkerPools(WorkerPoolSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
            uri.Param("sliced", "true");
        }).RequestSlice<WorkerPoolSummary>());
    }

    public List<Node> FindNodes(NodeSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return GetNodes(search).ListAll();
    }

    public Slice<Node> FindNodes(NodeSearch search, SliceReference sliceReference)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(sliceReference);
        return GetNodes(search).Slice(sliceReference);
    }

    public IEnumerable<Node> StreamNodes(NodeSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return GetNodes(search);
    }

    public Node GetNode(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ValidationUtils.CheckHasId(node);
        return GetNode(node.Id!);
    }

    public Node GetNode(string nodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        return webClient.Get(uri => uri.Path("nodes", nodeId)).Request<Node>();
    }

    public Node GetNodeByWorkerId(string workerId)
    {
        ArgumentNullException.ThrowIfNull(workerId);
        return webClient.Get(uri => uri.Path("workers", workerId, "node")).Request<Node>();
    }

    public Node ShutdownNode(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ValidationUtils.CheckHasId(node);
        return ShutdownNode(node.Id!);
    }

    public Node ShutdownNode(string nodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        return webClient.Delete(uri => uri.Path("nodes", nodeId)).Request<Node>();
    }

    public void AddNodeActionsForNode(Node node, params INodeAction[] actions)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(actions);
        ValidationUtils.CheckHasId(node);
        CheckHasWorkerPoolId(node);
        AddNodeActionsForNode(node.WorkerPoolId!, node.Id!, actions);
    }

    public void AddNodeActionsForNode(string workerPoolId, string nodeId, params INodeAction[] actions)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(nodeId);
        ArgumentNullException.ThrowIfNull(actions);
        AddNodeActions(
                workerPoolId,
                new List<NodeActionGroup> { new() { Actions = actions.Select(WithListFilter).ToList() } },
                new List<string> { nodeId });
    }

    public void AddNodeActions(string workerPoolId, params INodeAction[] actions)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(actions);
        AddNodeActions(workerPoolId, new NodeActionGroup { Actions = actions.ToList() });
    }

    public void AddNodeActions(string workerPoolId, params NodeActionGroup[] actionGroups)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(actionGroups);
        AddNodeActions(workerPoolId, actionGroups.ToList());
    }

    public void AddNodeActions(string workerPoolId, List<NodeActionGroup> actionGroups)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(actionGroups);
        PostNodeActions(workerPoolId, actionGroups, null);
    }

    public void AddNodeActions(string workerPoolId, List<NodeActionGroup> actionGroups, List<string> nodeIdFilterList)
    {
        ArgumentNullException.ThrowIfNull(workerPoolId);
        ArgumentNullException.ThrowIfNull(actionGroups);
        ArgumentNullException.ThrowIfNull(nodeIdFilterList);
        PostNodeActions(workerPoolId, actionGroups, nodeIdFilterList);
    }

    private void PostNodeActions(
            string workerPoolId, List<NodeActionGroup> actionGroups, List<string>? nodeIdFilterList)
    {
        AddNodeActionsRequest request = new()
        {
            ActionGroups = actionGroups,
            NodeIdFilterList = nodeIdFilterList
        };
        webClient.Post(uri => uri.Path(workerPoolId, "actions")).WithJsonBody(request).Request();
    }

    public void AddNodeActions(IWorkerPool workerPool, params INodeAction[] actions)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(actions);
        ValidationUtils.CheckHasId(workerPool.Id);
        AddNodeActions(workerPool.Id!, actions);
    }

    public void AddNodeActions(IWorkerPool workerPool, params NodeActionGroup[] actionGroups)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(actionGroups);
        ValidationUtils.CheckHasId(workerPool.Id);
        AddNodeActions(workerPool.Id!, actionGroups);
    }

    public void AddNodeActions(IWorkerPool workerPool, List<NodeActionGroup> actionGroups)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(actionGroups);
        ValidationUtils.CheckHasId(workerPool.Id);
        AddNodeActions(workerPool.Id!, actionGroups);
    }

    public void AddNodeActions(IWorkerPool workerPool, List<NodeActionGroup> actionGroups, List<string> nodeIdFilterList)
    {
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(actionGroups);
        ArgumentNullException.ThrowIfNull(nodeIdFilterList);
        ValidationUtils.CheckHasId(workerPool.Id);
        AddNodeActions(workerPool.Id!, actionGroups, nodeIdFilterList);
    }

    public NodeActionQueueSnapshot GetNodeActions(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ValidationUtils.CheckHasId(node);
        return GetNodeActions(node.Id!);
    }

    public NodeActionQueueSnapshot GetNodeActions(string nodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        return webClient.Get(uri => uri.Path("nodes", nodeId, "actions")).Request<NodeActionQueueSnapshot>();
    }

    public SearchClient<Node> GetNodes(NodeSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("nodes");
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
        }).RequestSlice<Node>());
    }

    public void Dispose() => webClient.Dispose();
}
