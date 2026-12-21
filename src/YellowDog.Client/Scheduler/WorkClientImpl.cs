using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Scheduler;

internal sealed class WorkClientImpl : IWorkClient
{
    private readonly PlatformWebClient webClient;

    private WorkClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static WorkClientImpl Create(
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
                "work",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new WorkClientImpl(webClient);
    }

    public WorkRequirement AddWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        return webClient.Post(uri => uri.Path("requirements")).WithJsonBody(workRequirement).Request<WorkRequirement>();
    }

    public WorkRequirement UpdateWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return webClient.Put(uri => uri.Path("requirements")).WithJsonBody(workRequirement).Request<WorkRequirement>();
    }

    public WorkRequirement GetWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return GetWorkRequirement(workRequirement.Id!);
    }

    public WorkRequirement GetWorkRequirement(string workRequirementId)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return webClient.Get(uri => uri.Path("requirements", workRequirementId)).Request<WorkRequirement>();
    }

    public WorkRequirement GetWorkRequirement(string @namespace, string workRequirementName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(workRequirementName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "requirements", workRequirementName)).Request<WorkRequirement>();
    }

    public WorkRequirement HoldWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return HoldWorkRequirement(workRequirement.Id!);
    }

    public WorkRequirement HoldWorkRequirement(string workRequirementId)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return TransitionWorkRequirement(workRequirementId, WorkRequirementStatus.Held);
    }

    public WorkRequirement StartWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return StartWorkRequirement(workRequirement.Id!);
    }

    public WorkRequirement StartWorkRequirement(string workRequirementId)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return TransitionWorkRequirement(workRequirementId, WorkRequirementStatus.Running);
    }

    public WorkRequirement FinishWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return FinishWorkRequirement(workRequirement.Id!);
    }

    public WorkRequirement FinishWorkRequirement(string workRequirementId)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return TransitionWorkRequirement(workRequirementId, WorkRequirementStatus.Finishing);
    }

    public WorkRequirement CancelWorkRequirement(WorkRequirement workRequirement)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        return CancelWorkRequirement(workRequirement, false);
    }

    public WorkRequirement CancelWorkRequirement(WorkRequirement workRequirement, bool abort)
    {
        ArgumentNullException.ThrowIfNull(workRequirement);
        ValidationUtils.CheckHasId(workRequirement);
        return CancelWorkRequirement(workRequirement.Id!, abort);
    }

    public WorkRequirement CancelWorkRequirement(string workRequirementId)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return CancelWorkRequirement(workRequirementId, false);
    }

    public WorkRequirement CancelWorkRequirement(string workRequirementId, bool abort)
    {
        ArgumentNullException.ThrowIfNull(workRequirementId);
        return TransitionWorkRequirement(workRequirementId, WorkRequirementStatus.Cancelling, abort);
    }

    private WorkRequirement TransitionWorkRequirement(string workRequirementId, WorkRequirementStatus nextStatus) =>
            TransitionWorkRequirement(workRequirementId, nextStatus, false);

    private WorkRequirement TransitionWorkRequirement(string workRequirementId, WorkRequirementStatus nextStatus, bool abortIfCancelling) =>
            webClient.Put(uri => uri.Path("requirements", workRequirementId, "transition", nextStatus).Param("abort", abortIfCancelling))
                    .Request<WorkRequirement>();

    public List<WorkRequirementSummary> FindAllWorkRequirements() =>
            GetWorkRequirements(new WorkRequirementSearch()).ListAll();

    public SearchClient<WorkRequirementSummary> GetWorkRequirements(WorkRequirementSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("requirements");
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
            uri.Param("sliced", "true");
        }).RequestSlice<WorkRequirementSummary>());
    }

    public List<Task> AddTasksToTaskGroup(TaskGroup taskGroup, List<Task> tasks)
    {
        ArgumentNullException.ThrowIfNull(taskGroup);
        ArgumentNullException.ThrowIfNull(tasks);
        ValidationUtils.CheckHasId(taskGroup);
        return AddTasksToTaskGroup(taskGroup.Id!, tasks);
    }

    public List<Task> AddTasksToTaskGroup(string taskGroupId, List<Task> tasks)
    {
        ArgumentNullException.ThrowIfNull(taskGroupId);
        ArgumentNullException.ThrowIfNull(tasks);
        return webClient.Post(uri => uri.Path("taskGroups", taskGroupId, "tasks")).WithJsonBody(tasks).RequestList<Task>();
    }

    public List<Task> AddTasksToTaskGroup(string @namespace, string workRequirementName, string taskGroupName, List<Task> tasks)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(workRequirementName);
        ArgumentNullException.ThrowIfNull(taskGroupName);
        ArgumentNullException.ThrowIfNull(tasks);
        return webClient.Post(uri => uri.Path("namespaces", @namespace, "requirements", workRequirementName, "taskGroups", taskGroupName, "tasks"))
                .WithJsonBody(tasks)
                .RequestList<Task>();
    }

    public Task GetTask(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        ValidationUtils.CheckHasId(task);
        return GetTask(task.Id!);
    }

    public Task GetTask(string taskId)
    {
        ArgumentNullException.ThrowIfNull(taskId);
        return webClient.Get(uri => uri.Path("tasks", taskId)).Request<Task>();
    }

    public Task CancelTask(Task task, bool abort)
    {
        ArgumentNullException.ThrowIfNull(task);
        ValidationUtils.CheckHasId(task);
        return CancelTask(task.Id!, abort);
    }

    public Task CancelTask(string taskId, bool abort)
    {
        ArgumentNullException.ThrowIfNull(taskId);
        return webClient.Put(uri => uri.Path("tasks", taskId, "cancel").Param("abort", abort)).Request<Task>();
    }

    public List<Task> FindTasks(TaskSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return GetTasks(search).ListAll();
    }

    public IEnumerable<Task> StreamTasks(TaskSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return GetTasks(search);
    }

    public Slice<Task> FindTasks(TaskSearch search, SliceReference sliceReference)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(sliceReference);
        return GetTasks(search).Slice(sliceReference);
    }

    public SearchClient<Task> GetTasks(TaskSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("tasks");
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
        }).RequestSlice<Task>());
    }

    public void Dispose() => webClient.Dispose();
}
