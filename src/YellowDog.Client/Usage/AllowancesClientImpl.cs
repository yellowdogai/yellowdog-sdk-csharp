using System.Collections.Generic;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Usage;

internal sealed class AllowancesClientImpl : IAllowancesClient
{
    private readonly PlatformWebClient webClient;

    private AllowancesClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static AllowancesClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string usageServiceUrl = servicesSchema.ResolveUrl(s => s.UsageServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                usageServiceUrl,
                "allowances",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new AllowancesClientImpl(webClient);
    }

    public Allowance AddAllowance(Allowance allowance)
    {
        ArgumentNullException.ThrowIfNull(allowance);
        return webClient.Post(_ => { }).WithJsonBody(allowance).Request<Allowance>();
    }

    public void DeleteAllowance(Allowance allowance)
    {
        ArgumentNullException.ThrowIfNull(allowance);
        ValidationUtils.CheckHasId(allowance);
        DeleteAllowance(allowance.Id!);
    }

    public void DeleteAllowance(string allowanceId)
    {
        ArgumentNullException.ThrowIfNull(allowanceId);
        webClient.Delete(uri => uri.Path(allowanceId)).Request();
    }

    public Allowance GetAllowance(Allowance allowance)
    {
        ArgumentNullException.ThrowIfNull(allowance);
        ValidationUtils.CheckHasId(allowance);
        return GetAllowance(allowance.Id!);
    }

    public Allowance GetAllowance(string allowanceId)
    {
        ArgumentNullException.ThrowIfNull(allowanceId);
        return webClient.Get(uri => uri.Path(allowanceId)).Request<Allowance>();
    }

    public Allowance BoostAllowance(Allowance allowance, int boostHours)
    {
        ArgumentNullException.ThrowIfNull(allowance);
        ValidationUtils.CheckHasId(allowance);
        return BoostAllowance(allowance.Id!, boostHours);
    }

    public Allowance BoostAllowance(string allowanceId, int boostHours)
    {
        ArgumentNullException.ThrowIfNull(allowanceId);
        return webClient.Post(uri => uri.Path(allowanceId, "boost", boostHours)).Request<Allowance>();
    }

    public SearchClient<Allowance> GetAllowances(AllowanceSearch allowanceSearch)
    {
        ArgumentNullException.ThrowIfNull(allowanceSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            QueryParameters.AppendFrom(uri, allowanceSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Allowance>());
    }

    public List<AllowanceExhaustedNotification> CheckComputeRequirementExhaustion(ComputeRequirement computeRequirement)
    {
        ArgumentNullException.ThrowIfNull(computeRequirement);
        return webClient.Put(uri => uri.Path("requirement")).WithJsonBody(computeRequirement).RequestList<AllowanceExhaustedNotification>();
    }

    public void Dispose() => webClient.Dispose();
}
