using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Compute;

internal sealed class ComputeClientImpl : IComputeClient
{
    private readonly PlatformWebClient webClient;

    internal ComputeClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static ComputeClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string computeServiceUrl = servicesSchema.ResolveUrl(s => s.ComputeServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                computeServiceUrl,
                "compute",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new ComputeClientImpl(webClient);
    }

    private static List<InstanceId> GetInstanceIds(List<Instance> instances) =>
            instances.Select(i => i.Id!).ToList();

    private static void CheckInstanceSourceIds(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        HashSet<string> requirementSourceIds = (computeRequirement.ProvisionStrategy.Sources ?? [])
                .Select(source => source.Id!)
                .ToHashSet();

        bool allSourceIdsInRequirement = instanceIds.All(id => requirementSourceIds.Contains(id.SourceId));
        if (!allSourceIdsInRequirement)
        {
            throw new ArgumentException("Instances must be part of the specified compute requirement");
        }
    }

    public ComputeRequirement AddComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        return webClient.Post(uri => uri.Path("requirements")).WithJsonBody(computeRequirement).Request<ComputeRequirement>();
    }

    public ComputeRequirement UpdateComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        return UpdateComputeRequirement(computeRequirement, false);
    }

    public ComputeRequirement UpdateComputeRequirement(ComputeRequirement computeRequirement, bool reprovision)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return webClient
                .Put(uri => uri.Path("requirements").Param("reprovision", reprovision))
                .WithJsonBody(computeRequirement)
                .Request<ComputeRequirement>();
    }

    public ComputeRequirement GetComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return GetComputeRequirement(computeRequirement.Id!);
    }

    public ComputeRequirement GetComputeRequirement(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return webClient.Get(uri => uri.Path("requirements", computeRequirementId)).Request<ComputeRequirement>();
    }

    public ComputeRequirement GetComputeRequirement(string @namespace, string computeRequirementName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(computeRequirementName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "requirements", computeRequirementName)).Request<ComputeRequirement>();
    }

    public ComputeRequirement StopComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return StopComputeRequirement(computeRequirement.Id!);
    }

    public ComputeRequirement StopComputeRequirement(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return TransitionComputeRequirement(computeRequirementId, ComputeRequirementStatus.Stopped);
    }

    public ComputeRequirement StartComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return StartComputeRequirement(computeRequirement.Id!);
    }

    public ComputeRequirement StartComputeRequirement(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return TransitionComputeRequirement(computeRequirementId, ComputeRequirementStatus.Running);
    }

    public ComputeRequirement TerminateComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return TerminateComputeRequirement(computeRequirement.Id!);
    }

    public ComputeRequirement TerminateComputeRequirement(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return TransitionComputeRequirement(computeRequirementId, ComputeRequirementStatus.Terminated);
    }

    public ComputeRequirement ReprovisionComputeRequirement(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return ReprovisionComputeRequirement(computeRequirement.Id!);
    }

    public ComputeRequirement ReprovisionComputeRequirement(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return TransitionComputeRequirement(computeRequirementId, ComputeRequirementStatus.Provisioning);
    }

    private ComputeRequirement TransitionComputeRequirement(string computeRequirementId, ComputeRequirementStatus nextStatus) =>
            webClient.Put(uri => uri.Path("requirements", computeRequirementId, "transition", nextStatus)).Request<ComputeRequirement>();

    public ComputeRequirement UpdateComputeRequirementAutoShutdown(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return webClient.Put(uri => uri.Path("requirements", computeRequirementId, "autoShutdown")).Request<ComputeRequirement>();
    }

    public ComputeRequirement UpdateComputeRequirementAutoShutdown(string computeRequirementId, AutoShutdown autoShutdown)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        ArgumentNullException.ThrowIfNull(autoShutdown);
        return webClient.Put(uri => uri.Path("requirements", computeRequirementId, "autoShutdown"))
                .WithJsonBody(autoShutdown)
                .Request<ComputeRequirement>();
    }

    public SearchClient<Instance> GetInstances(InstanceSearch instanceSearch)
    {
        ArgumentNullException.ThrowIfNull(instanceSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("instances");
            QueryParameters.AppendFrom(uri, instanceSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Instance>());
    }

    public void StopInstances(ComputeRequirement computeRequirement, List<Instance> instances)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instances);
        StopInstancesById(computeRequirement, GetInstanceIds(instances));
    }

    public void StopInstancesById(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instanceIds);
        ValidationUtils.CheckHasId(computeRequirement);
        TransitionInstances(computeRequirement, InstanceStatus.Stopped, instanceIds);
    }

    public void StartInstances(ComputeRequirement computeRequirement, List<Instance> instances)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instances);
        StartInstancesById(computeRequirement, GetInstanceIds(instances));
    }

    public void StartInstancesById(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instanceIds);
        ValidationUtils.CheckHasId(computeRequirement);
        TransitionInstances(computeRequirement, InstanceStatus.Running, instanceIds);
    }

    public void TerminateInstances(ComputeRequirement computeRequirement, List<Instance> instances)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instances);
        TerminateInstancesById(computeRequirement, GetInstanceIds(instances));
    }

    public void TerminateInstancesById(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instanceIds);
        ValidationUtils.CheckHasId(computeRequirement);
        TransitionInstances(computeRequirement, InstanceStatus.Terminated, instanceIds);
    }

    public void RestartInstances(ComputeRequirement computeRequirement, List<Instance> instances)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instances);
        RestartInstancesById(computeRequirement, GetInstanceIds(instances));
    }

    public void RestartInstancesById(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instanceIds);
        ValidationUtils.CheckHasId(computeRequirement);
        TransitionInstances(computeRequirement, InstanceStatus.Pending, instanceIds);
    }

    public void DeprovisionInstances(ComputeRequirement computeRequirement, List<Instance> instances)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instances);
        DeprovisionInstancesById(computeRequirement, GetInstanceIds(instances));
    }

    public void DeprovisionInstancesById(ComputeRequirement computeRequirement, List<InstanceId> instanceIds)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ArgumentNullException.ThrowIfNull(instanceIds);
        ValidationUtils.CheckHasId(computeRequirement);
        CheckInstanceSourceIds(computeRequirement, instanceIds);
        webClient.Put(uri => uri.Path("requirements", computeRequirement.Id!, "instances", "deprovision")).WithJsonBody(instanceIds).Request();
    }

    private void TransitionInstances(ComputeRequirement computeRequirement, InstanceStatus nextStatus, List<InstanceId> instanceIds)
    {
        CheckInstanceSourceIds(computeRequirement, instanceIds);
        webClient
                .Put(uri => uri.Path("requirements", computeRequirement.Id!, "instances", "transition", nextStatus))
                .WithJsonBody(instanceIds)
                .Request();
    }

    public bool IsComputeRequirementUpdating(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        ValidationUtils.CheckHasId(computeRequirement);
        return IsComputeRequirementUpdating(computeRequirement.Id!);
    }

    public bool IsComputeRequirementUpdating(string computeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementId);
        return webClient.Get(uri => uri.Path("requirements", computeRequirementId, "updating")).Request<bool>();
    }

    public SearchClient<ComputeRequirement> GetComputeRequirements(ComputeRequirementSearch computeRequirementSearch)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("requirements");
            QueryParameters.AppendFrom(uri, computeRequirementSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<ComputeRequirement>());
    }

    public SearchClient<ComputeRequirementSummary> GetComputeRequirementSummaries(ComputeRequirementSummarySearch computeRequirementSummarySearch)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementSummarySearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("requirements");
            QueryParameters.AppendFrom(uri, computeRequirementSummarySearch);
            QueryParameters.AppendFrom(uri, sliceReference);
            uri.Param("summaries", "true");
        }).RequestSlice<ComputeRequirementSummary>());
    }

    public ComputeSourceTemplate AddComputeSourceTemplate(ComputeSourceTemplate computeSourceTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeSourceTemplate);
        return webClient.Post(uri => uri.Path("templates", "sources")).WithJsonBody(computeSourceTemplate).Request<ComputeSourceTemplate>();
    }

    public ComputeSourceTemplate UpdateComputeSourceTemplate(ComputeSourceTemplate computeSourceTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeSourceTemplate);
        ValidationUtils.CheckHasId(computeSourceTemplate);
        return webClient.Put(uri => uri.Path("templates", "sources")).WithJsonBody(computeSourceTemplate).Request<ComputeSourceTemplate>();
    }

    public void DeleteComputeSourceTemplate(ComputeSourceTemplate computeSourceTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeSourceTemplate);
        ValidationUtils.CheckHasId(computeSourceTemplate);
        DeleteComputeSourceTemplate(computeSourceTemplate.Id!);
    }

    public void DeleteComputeSourceTemplate(string computeSourceTemplateId)
    {
        ArgumentNullException.ThrowIfNull(computeSourceTemplateId);
        webClient.Delete(uri => uri.Path("templates", "sources", computeSourceTemplateId)).Request();
    }

    public ComputeSourceTemplate GetComputeSourceTemplate(string computeSourceTemplateId)
    {
        ArgumentNullException.ThrowIfNull(computeSourceTemplateId);
        return webClient.Get(uri => uri.Path("templates", "sources", computeSourceTemplateId)).Request<ComputeSourceTemplate>();
    }

    public ComputeSourceTemplate GetComputeSourceTemplateByName(string @namespace, string computeSourceTemplateName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(computeSourceTemplateName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "templates", "sources", computeSourceTemplateName)).Request<ComputeSourceTemplate>();
    }

    public List<ComputeSourceTemplateSummary> FindAllComputeSourceTemplates() =>
            GetComputeSourceTemplates(new ComputeSourceTemplateSearch()).ListAll();

    public SearchClient<ComputeSourceTemplateSummary> GetComputeSourceTemplates(ComputeSourceTemplateSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("templates", "sources");
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
            uri.Param("sliced", "true");
        }).RequestSlice<ComputeSourceTemplateSummary>());
    }

    public IComputeRequirementTemplate AddComputeRequirementTemplate(IComputeRequirementTemplate computeRequirementTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplate);
        return webClient.Post(uri => uri.Path("templates", "requirements")).WithJsonBody(computeRequirementTemplate).Request<IComputeRequirementTemplate>();
    }

    public IComputeRequirementTemplate UpdateComputeRequirementTemplate(IComputeRequirementTemplate computeRequirementTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplate);
        ValidationUtils.CheckHasId(computeRequirementTemplate.Id);
        return webClient.Put(uri => uri.Path("templates", "requirements")).WithJsonBody(computeRequirementTemplate).Request<IComputeRequirementTemplate>();
    }

    public void DeleteComputeRequirementTemplate(IComputeRequirementTemplate computeRequirementTemplate)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplate);
        ValidationUtils.CheckHasId(computeRequirementTemplate.Id);
        DeleteComputeRequirementTemplate(computeRequirementTemplate.Id!);
    }

    public void DeleteComputeRequirementTemplate(string computeRequirementTemplateId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateId);
        webClient.Delete(uri => uri.Path("templates", "requirements", computeRequirementTemplateId)).Request();
    }

    public IComputeRequirementTemplate GetComputeRequirementTemplate(string computeRequirementTemplateId)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateId);
        return webClient.Get(uri => uri.Path("templates", "requirements", computeRequirementTemplateId)).Request<IComputeRequirementTemplate>();
    }

    public IComputeRequirementTemplate GetComputeRequirementTemplate(string @namespace, string name)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(name);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "templates", "requirements", name)).Request<IComputeRequirementTemplate>();
    }

    public List<ComputeRequirementTemplateSummary> FindAllComputeRequirementTemplates() =>
            GetComputeRequirementTemplates(new ComputeRequirementTemplateSearch()).ListAll();

    public SearchClient<ComputeRequirementTemplateSummary> GetComputeRequirementTemplates(ComputeRequirementTemplateSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("templates", "requirements");
            QueryParameters.AppendFrom(uri, sliceReference);
            QueryParameters.AppendFrom(uri, search);
            uri.Param("sliced", "true");
        }).RequestSlice<ComputeRequirementTemplateSummary>());
    }

    public ComputeRequirement ProvisionComputeRequirementTemplate(ComputeRequirementTemplateUsage computeRequirementTemplateUsage)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateUsage);
        return webClient.Post(uri => uri.Path("templates", "provision")).WithJsonBody(computeRequirementTemplateUsage).Request<ComputeRequirement>();
    }

    public IComputeRequirementTemplateTestResult TestComputeRequirementTemplate(ComputeRequirementTemplateUsage computeRequirementTemplateUsage)
    {
        ArgumentNullException.ThrowIfNull(computeRequirementTemplateUsage);
        return webClient.Put(uri => uri.Path("templates", "test")).WithJsonBody(computeRequirementTemplateUsage).Request<IComputeRequirementTemplateTestResult>();
    }

    public BestComputeSourceReport GetBestComputeSourceReportByComputeRequirement(string provisionedComputeRequirementId)
    {
        ArgumentNullException.ThrowIfNull(provisionedComputeRequirementId);
        return webClient.Get(uri => uri.Path("templates", "provision", "report", "requirements", provisionedComputeRequirementId)).Request<BestComputeSourceReport>();
    }

    public void Dispose() => webClient.Dispose();
}
