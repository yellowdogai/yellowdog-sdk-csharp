using System.Collections.Generic;
using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Account;

internal sealed class AccountClientImpl : IAccountClient
{
    private readonly PlatformWebClient webClient;

    internal AccountClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static AccountClientImpl Create(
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
                "account",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new AccountClientImpl(webClient);
    }

    public User GetUser(string userId)
    {
        ArgumentNullException.ThrowIfNull(userId);
        return webClient.Get(uri => uri.Path("users", userId)).Request<User>();
    }

    public SearchClient<User> GetUsers(UserSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => SearchUsers(search, sliceReference));
    }

    private Slice<User> SearchUsers(UserSearch search, SliceReference sliceReference) =>
            webClient.Get(uri =>
            {
                uri.Path("users");
                QueryParameters.AppendFrom(uri, search);
                QueryParameters.AppendFrom(uri, sliceReference);
            }).RequestSlice<User>();

    public SearchClient<GroupSummary> GetUserGroups(string userId)
    {
        ArgumentNullException.ThrowIfNull(userId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("users", userId, "groups");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<GroupSummary>());
    }

    public Application GetApplication(string applicationId)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        return webClient.Get(uri => uri.Path("applications", applicationId)).Request<Application>();
    }

    public Application UpdateApplication(string applicationId, UpdateApplicationRequest request)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Put(uri => uri.Path("applications", applicationId)).WithJsonBody(request).Request<Application>();
    }

    public AddApplicationResponse AddApplication(AddApplicationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Post(uri => uri.Path("applications")).WithJsonBody(request).Request<AddApplicationResponse>();
    }

    public ApiKey RegenerateApplicationApiKey(string applicationId)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        return webClient.Post(uri => uri.Path("applications", applicationId, "key")).Request<ApiKey>();
    }

    public SearchClient<Application> GetApplications(ApplicationSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("applications");
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Application>());
    }

    public SearchClient<GroupSummary> GetApplicationGroups(string applicationId)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("applications", applicationId, "groups");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<GroupSummary>());
    }

    public void DeleteApplication(string applicationId)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        webClient.Delete(uri => uri.Path("applications", applicationId)).Request();
    }

    public List<PermissionDetail> ListPermissions() =>
            webClient.Get(uri => uri.Path("permissions")).RequestList<PermissionDetail>();

    public Role GetRole(string roleId)
    {
        ArgumentNullException.ThrowIfNull(roleId);
        return webClient.Get(uri => uri.Path("roles", roleId)).Request<Role>();
    }

    public SearchClient<Role> GetRoles(RoleSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("roles");
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Role>());
    }

    public SearchClient<GroupSummary> GetRoleGroups(string roleId)
    {
        ArgumentNullException.ThrowIfNull(roleId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("roles", roleId, "groups");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<GroupSummary>());
    }

    public Group GetGroup(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return webClient.Get(uri => uri.Path("groups", groupId)).Request<Group>();
    }

    public Group AddGroup(AddGroupRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Post(uri => uri.Path("groups")).WithJsonBody(request).Request<Group>();
    }

    public Group UpdateGroup(string groupId, UpdateGroupRequest request)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(request);
        return webClient.Put(uri => uri.Path("groups", groupId)).WithJsonBody(request).Request<Group>();
    }

    public SearchClient<User> GetGroupUsers(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("groups", groupId, "users");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<User>());
    }

    public SearchClient<Application> GetGroupApplications(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("groups", groupId, "applications");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Application>());
    }

    public SearchClient<Role> GetGroupRoles(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("groups", groupId, "roles");
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<Role>());
    }

    public SearchClient<GroupSummary> GetGroups(GroupSearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("groups");
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<GroupSummary>());
    }

    public void AddUserToGroup(string groupId, string userId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(userId);
        webClient.Put(uri => uri.Path("groups", groupId, "users", userId)).Request();
    }

    public void AddApplicationToGroup(string groupId, string applicationId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(applicationId);
        webClient.Put(uri => uri.Path("groups", groupId, "applications", applicationId)).Request();
    }

    public void AddRoleToGroup(string groupId, string roleId, RoleScope scope)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(roleId);
        ArgumentNullException.ThrowIfNull(scope);
        webClient.Put(uri => uri.Path("groups", groupId, "roles", roleId)).WithJsonBody(scope).Request();
    }

    public void RemoveUserFromGroup(string groupId, string userId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(userId);
        webClient.Delete(uri => uri.Path("groups", groupId, "users", userId)).Request();
    }

    public void RemoveApplicationFromGroup(string groupId, string applicationId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(applicationId);
        webClient.Delete(uri => uri.Path("groups", groupId, "applications", applicationId)).Request();
    }

    public void RemoveRoleFromGroup(string groupId, string roleId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(roleId);
        webClient.Delete(uri => uri.Path("groups", groupId, "roles", roleId)).Request();
    }

    public void DeleteGroup(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        webClient.Delete(uri => uri.Path("groups", groupId)).Request();
    }

    public void Dispose() => webClient.Dispose();
}
