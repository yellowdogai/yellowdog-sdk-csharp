using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Namespaces;

internal sealed class NamespacesClientImpl : INamespacesClient
{
    private readonly PlatformWebClient webClient;

    internal NamespacesClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static NamespacesClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string accountServiceUrl = servicesSchema.ResolveUrl(s => s.AccountServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                accountServiceUrl,
                "namespaces",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new NamespacesClientImpl(webClient);
    }

    public Namespace GetNamespace(string namespaceId)
    {
        ArgumentNullException.ThrowIfNull(namespaceId);
        return webClient.Get(uri => uri.Path(namespaceId)).Request<Namespace>();
    }

    public SearchClient<Namespace> GetNamespaces(NamespaceSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Namespace>());
    }

    public string CreateNamespace(CreateNamespaceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Post(_ => { }).WithJsonBody(request).RequestString();
    }

    public void DeleteNamespace(string namespaceId)
    {
        ArgumentNullException.ThrowIfNull(namespaceId);
        webClient.Delete(uri => uri.Path(namespaceId)).Request();
    }

    public void SaveNamespacePolicy(NamespacePolicy namespacePolicy)
    {
        ArgumentNullException.ThrowIfNull(namespacePolicy);
        webClient.Put(uri => uri.Path(namespacePolicy.Namespace, "policy")).WithJsonBody(namespacePolicy).Request();
    }

    public NamespacePolicy GetNamespacePolicy(string @namespace)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        return webClient.Get(uri => uri.Path(@namespace, "policy")).Request<NamespacePolicy>();
    }

    public void DeleteNamespacePolicy(string @namespace)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        webClient.Delete(uri => uri.Path(@namespace, "policy")).Request();
    }

    public SearchClient<NamespacePolicy> GetNamespacePolicies(NamespacePolicySearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("policies");
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<NamespacePolicy>());
    }

    public void Dispose() => webClient.Dispose();
}
