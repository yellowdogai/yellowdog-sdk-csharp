using System.Text.Json;

using YellowDog.Client.Common;
using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Retry;
using YellowDog.Client.Model;

namespace YellowDog.Client.Images;

internal sealed class ImagesClientImpl : IImagesClient
{
    private readonly PlatformWebClient webClient;

    private ImagesClientImpl(PlatformWebClient webClient)
    {
        this.webClient = webClient;
    }

    public static ImagesClientImpl Create(
            ServicesSchema servicesSchema,
            IAuthenticationHeadersProvider authenticationHeadersProvider,
            JsonSerializerOptions jsonOptions,
            UserAgent userAgent,
            HttpRetryPolicy retry
    )
    {
        string imagesServiceUrl = servicesSchema.ResolveUrl(s => s.ImagesServiceUrl);

        PlatformWebClient webClient = PlatformWebClient.Create(
                imagesServiceUrl,
                "images",
                authenticationHeadersProvider,
                jsonOptions,
                userAgent,
                retry,
                servicesSchema.ConnectionTimeout,
                servicesSchema.RequestTimeout
        );

        return new ImagesClientImpl(webClient);
    }

    public MachineImageFamily AddImageFamily(MachineImageFamily family)
    {
        ArgumentNullException.ThrowIfNull(family);
        return webClient.Post(uri => uri.Path("families")).WithJsonBody(family).Request<MachineImageFamily>();
    }

    public MachineImageGroup AddImageGroup(MachineImageFamily family, MachineImageGroup group)
    {
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(group);
        return webClient.Post(uri => uri.Path("families", family.Id!, "groups")).WithJsonBody(group).Request<MachineImageGroup>();
    }

    public MachineImage AddImage(MachineImageGroup group, MachineImage image)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(image);
        return webClient.Post(uri => uri.Path("groups", group.Id!, "images")).WithJsonBody(image).Request<MachineImage>();
    }

    public MachineImageFamily UpdateImageFamily(MachineImageFamily family)
    {
        ArgumentNullException.ThrowIfNull(family);
        return webClient.Put(uri => uri.Path("families")).WithJsonBody(family).Request<MachineImageFamily>();
    }

    public MachineImageGroup UpdateImageGroup(MachineImageGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return webClient.Put(uri => uri.Path("groups")).WithJsonBody(group).Request<MachineImageGroup>();
    }

    public MachineImage UpdateImage(MachineImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return webClient.Put(uri => uri.Path("images")).WithJsonBody(image).Request<MachineImage>();
    }

    public void DeleteImageFamily(MachineImageFamily family)
    {
        ArgumentNullException.ThrowIfNull(family);
        webClient.Delete(uri => uri.Path("families", family.Id!)).Request();
    }

    public void DeleteImageGroup(MachineImageGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        webClient.Delete(uri => uri.Path("groups", group.Id!)).Request();
    }

    public void DeleteImage(MachineImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        webClient.Delete(uri => uri.Path("images", image.Id!)).Request();
    }

    public MachineImageFamily GetImageFamily(string @namespace, string familyName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(familyName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "families", familyName)).Request<MachineImageFamily>();
    }

    public MachineImageFamily GetImageFamily(string familyId)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        return webClient.Get(uri => uri.Path("families", familyId)).Request<MachineImageFamily>();
    }

    public MachineImageGroup GetLatestImageGroupByFamily(string @namespace, string familyName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(familyName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "families", familyName, "groups", "latest")).Request<MachineImageGroup>();
    }

    public MachineImageGroup GetLatestImageGroupByFamily(string familyId)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        return webClient.Get(uri => uri.Path("families", familyId, "groups", "latest")).Request<MachineImageGroup>();
    }

    public MachineImageGroup GetImageGroup(string @namespace, string familyName, string groupName)
    {
        ArgumentNullException.ThrowIfNull(@namespace, nameof(@namespace));
        ArgumentNullException.ThrowIfNull(familyName);
        ArgumentNullException.ThrowIfNull(groupName);
        return webClient.Get(uri => uri.Path("namespaces", @namespace, "families", familyName, "groups", groupName)).Request<MachineImageGroup>();
    }

    public MachineImageGroup GetImageGroup(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return webClient.Get(uri => uri.Path("groups", groupId)).Request<MachineImageGroup>();
    }

    public MachineImage GetImage(string imageId)
    {
        ArgumentNullException.ThrowIfNull(imageId);
        return webClient.Get(uri => uri.Path("images", imageId)).Request<MachineImage>();
    }

    public SearchClient<MachineImageFamilySummary> GetImageFamilies(MachineImageFamilySearch search)
    {
        ArgumentNullException.ThrowIfNull(search);
        return new(sliceReference => webClient.Get(uri =>
        {
            uri.Path("families");
            QueryParameters.AppendFrom(uri, search);
            QueryParameters.AppendFrom(uri, sliceReference);
        }).RequestSlice<MachineImageFamilySummary>());
    }

    public void Dispose() => webClient.Dispose();
}
