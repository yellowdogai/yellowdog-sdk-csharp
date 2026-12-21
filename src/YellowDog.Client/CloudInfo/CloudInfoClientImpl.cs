using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.CloudInfo;

internal sealed class CloudInfoClientImpl : ICloudInfoClient
{
    private readonly PlatformWebClient webClient;

    private CloudInfoClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static CloudInfoClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string serviceUrl = servicesSchema.ResolveUrl(s => s.CloudInfoServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                serviceUrl,
                "cloudInfo",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new CloudInfoClientImpl(webClient);
    }

    public SearchClient<Region> GetRegions(RegionSearch regionSearch)
    {
        ArgumentNullException.ThrowIfNull(regionSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("regions");
            QueryParameters.AppendFrom(uri, regionSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Region>());
    }

    public SearchClient<SubRegion> GetSubRegions(SubRegionSearch subRegionSearch)
    {
        ArgumentNullException.ThrowIfNull(subRegionSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("subRegions");
            QueryParameters.AppendFrom(uri, subRegionSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<SubRegion>());
    }

    public SearchClient<InstanceType> GetInstanceTypes(InstanceTypeSearch instanceTypeSearch)
    {
        ArgumentNullException.ThrowIfNull(instanceTypeSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("instanceTypes");
            QueryParameters.AppendFrom(uri, instanceTypeSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<InstanceType>());
    }

    public SearchClient<InstanceTypePrice> GetInstanceTypePrices(InstanceTypePriceSearch instanceTypePriceSearch)
    {
        ArgumentNullException.ThrowIfNull(instanceTypePriceSearch);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("instanceTypePrices");
            QueryParameters.AppendFrom(uri, instanceTypePriceSearch);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<InstanceTypePrice>());
    }

    public void Dispose() => webClient.Dispose();
}
