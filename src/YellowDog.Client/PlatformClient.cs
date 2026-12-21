using System;

using YellowDog.Client.Account;
using YellowDog.Client.CloudInfo;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Compute;
using YellowDog.Client.Images;
using YellowDog.Client.Model;
using YellowDog.Client.Namespaces;
using YellowDog.Client.Scheduler;
using YellowDog.Client.Usage;

namespace YellowDog.Client;

/// <summary>
/// The main API entry point for accessing YellowDog Platform Services.
/// </summary>
public sealed class PlatformClient : IDisposable
{
    public IAccountClient AccountClient { get; }

    public IApplicationClient ApplicationClient { get; }

    public IKeyringClient KeyringClient { get; }

    public IComputeClient ComputeClient { get; }

    public IImagesClient ImagesClient { get; }

    public INamespacesClient NamespacesClient { get; }

    public IWorkClient WorkClient { get; }

    public IWorkerPoolClient WorkerPoolClient { get; }

    public IAllowancesClient AllowancesClient { get; }

    public ICloudInfoClient CloudInfoClient { get; }

    private PlatformClient(
            IAccountClient accountClient,
            IApplicationClient applicationClient,
            IKeyringClient keyringClient,
            IComputeClient computeClient,
            IImagesClient imagesClient,
            INamespacesClient namespacesClient,
            IWorkClient workClient,
            IWorkerPoolClient workerPoolClient,
            IAllowancesClient allowancesClient,
            ICloudInfoClient cloudInfoClient)
    {
        AccountClient = accountClient;
        ApplicationClient = applicationClient;
        KeyringClient = keyringClient;
        ComputeClient = computeClient;
        ImagesClient = imagesClient;
        NamespacesClient = namespacesClient;
        WorkClient = workClient;
        WorkerPoolClient = workerPoolClient;
        AllowancesClient = allowancesClient;
        CloudInfoClient = cloudInfoClient;
    }

    /// <summary>
    /// Constructs a new <see cref="PlatformClient"/> using the supplied <see cref="ServicesSchema"/> to connect
    /// to YellowDog Platform Services with the supplied API key, identifying the application in the User-Agent header
    /// that it sends.
    /// </summary>
    /// <remarks>
    /// Identifying the application is recommended. It lets YellowDog see which applications, and which versions of
    /// them, use the platform, so YellowDog can provide you with better support.
    /// </remarks>
    /// <param name="servicesSchema">The URLs, timeouts and retries to use to connect to YellowDog.</param>
    /// <param name="apiKey">The API key to authenticate with.</param>
    /// <param name="products">
    /// The products that identify the application, such as <c>new Product("my-app", "1.2.0")</c>. The User-Agent
    /// header lists them in the order given, after the SDK and .NET versions. List the application itself last, and
    /// anything it is built on before it, such as a framework that your applications share.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument, or one of the products, is null.</exception>
    /// <exception cref="ArgumentException">The API key has no ID or no secret.</exception>
    public static PlatformClient Create(ServicesSchema servicesSchema, ApiKey apiKey, params Product[] products)
    {
        ArgumentNullException.ThrowIfNull(servicesSchema);
        ArgumentNullException.ThrowIfNull(products);
        if (Array.Exists(products, product => product is null))
        {
            throw new ArgumentNullException(nameof(products), "The products must not contain null.");
        }

        IAuthenticationHeadersProvider authenticationHeadersProvider = new ApiKeyAuthenticationHeadersProvider(apiKey);
        System.Text.Json.JsonSerializerOptions jsonOptions = JsonOptionsFactory.Create();
        UserAgent userAgent = UserAgent.ForThisSdk(products);
        HttpRetryPolicy retry = HttpRetryPolicy.From(servicesSchema.Retry);

        return new PlatformClient(
                AccountClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                ApplicationClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                KeyringClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                ComputeClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                ImagesClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                NamespacesClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                WorkClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                WorkerPoolClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                AllowancesClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry),
                CloudInfoClientImpl.Create(servicesSchema, authenticationHeadersProvider, jsonOptions, userAgent, retry));
    }

    /// <summary>
    /// Releases any client resources, such as underlying HTTP connections.
    /// </summary>
    public void Dispose()
    {
        AccountClient.Dispose();
        ApplicationClient.Dispose();
        KeyringClient.Dispose();
        ComputeClient.Dispose();
        ImagesClient.Dispose();
        NamespacesClient.Dispose();
        WorkClient.Dispose();
        WorkerPoolClient.Dispose();
        AllowancesClient.Dispose();
        CloudInfoClient.Dispose();
    }
}
