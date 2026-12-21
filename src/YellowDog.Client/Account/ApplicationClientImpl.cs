using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Account;

internal sealed class ApplicationClientImpl : IApplicationClient
{
    private readonly PlatformWebClient webClient;

    private ApplicationClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static ApplicationClientImpl Create(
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
                "application",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new ApplicationClientImpl(webClient);
    }

    public ApplicationDetails GetApplicationDetails() =>
            webClient.Get(_ => { }).Request<ApplicationDetails>();

    public void Dispose() => webClient.Dispose();
}
