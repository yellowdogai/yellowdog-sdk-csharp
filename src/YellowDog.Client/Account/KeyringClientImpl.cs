using System.Collections.Generic;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Account;

internal sealed class KeyringClientImpl : IKeyringClient
{
    private readonly PlatformWebClient webClient;

    internal KeyringClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static KeyringClientImpl Create(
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
                "keyrings",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new KeyringClientImpl(webClient);
    }

    public Keyring CreateKeyring(string name, string description)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);
        return AddKeyring(name, description).Keyring!;
    }

    public CreateKeyringResponse AddKeyring(string name, string description)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);
        CreateKeyringRequest request = new() { Name = name, Description = description };
        return webClient.Post(_ => { }).WithJsonBody(request).Request<CreateKeyringResponse>();
    }

    public Keyring GetKeyring(string keyringId)
    {
        ArgumentNullException.ThrowIfNull(keyringId);
        return webClient.Get(uri => uri.Path(keyringId)).Request<Keyring>();
    }

    public Keyring UpdateKeyring(string keyringId, UpdateKeyringRequest request)
    {
        ArgumentNullException.ThrowIfNull(keyringId);
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Put(uri => uri.Path(keyringId)).WithJsonBody(request).Request<Keyring>();
    }

    public void DeleteKeyring(Keyring keyring)
    {
        ArgumentNullException.ThrowIfNull(keyring);
        DeleteKeyring(keyring.Name!);
    }

    public void DeleteKeyring(string keyringName)
    {
        ArgumentNullException.ThrowIfNull(keyringName);
        webClient.Delete(uri => uri.Path(keyringName)).Request();
    }

    public List<KeyringSummary> FindAllKeyrings() =>
            webClient.Get(_ => { }).RequestList<KeyringSummary>();

    public SearchClient<KeyringSummary> GetKeyrings(KeyringSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
            uri.Param("sliced", "true");
        }).RequestSlice<KeyringSummary>());
    }

    public Keyring GrantApplicationAccessToKeyring(string keyringName, string applicationId, ApiKey applicationApiKey)
    {
        ArgumentNullException.ThrowIfNull(keyringName);
        ArgumentNullException.ThrowIfNull(applicationId);
        ArgumentNullException.ThrowIfNull(applicationApiKey);
        GrantApplicationAccessRequest request = new() { ApplicationApiKey = applicationApiKey };
        return webClient
                .Put(uri => uri.Path(keyringName, "access", "applications", applicationId))
                .WithJsonBody(request)
                .Request<Keyring>();
    }

    public Keyring RevokeApplicationAccessToKeyring(string keyringName, string applicationId)
    {
        ArgumentNullException.ThrowIfNull(keyringName);
        ArgumentNullException.ThrowIfNull(applicationId);
        return webClient
                .Delete(uri => uri.Path(keyringName, "access", "applications", applicationId))
                .Request<Keyring>();
    }

    public Keyring PutCredential(Keyring keyring, ICredential credential)
    {
        ArgumentNullException.ThrowIfNull(keyring);
        ArgumentNullException.ThrowIfNull(credential);
        return PutCredential(keyring.Name!, credential);
    }

    public Keyring PutCredential(string keyringName, ICredential credential)
    {
        ArgumentNullException.ThrowIfNull(keyringName);
        ArgumentNullException.ThrowIfNull(credential);
        return webClient.Put(uri => uri.Path(keyringName, "credentials")).WithJsonBody(credential).Request<Keyring>();
    }

    public Keyring DeleteCredential(Keyring keyring, string credentialName)
    {
        ArgumentNullException.ThrowIfNull(keyring);
        ArgumentNullException.ThrowIfNull(credentialName);
        return DeleteCredential(keyring.Name!, credentialName);
    }

    public Keyring DeleteCredential(string keyringName, string credentialName)
    {
        ArgumentNullException.ThrowIfNull(keyringName);
        ArgumentNullException.ThrowIfNull(credentialName);
        return webClient.Delete(uri => uri.Path(keyringName, "credentials", credentialName)).Request<Keyring>();
    }

    public void Dispose() => webClient.Dispose();
}
