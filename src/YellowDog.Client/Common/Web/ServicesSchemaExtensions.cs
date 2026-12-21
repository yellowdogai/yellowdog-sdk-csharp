using System;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web;

internal static class ServicesSchemaExtensions
{
    /// <summary>
    /// The URL used when neither a per-service URL nor <see cref="ServicesSchema.DefaultUrl"/> is set.
    /// </summary>
    public const string DefaultApiUrl = "https://api.yellowdog.ai";

    /// <summary>
    /// Resolves a per-service URL, falling back to <see cref="ServicesSchema.DefaultUrl"/> and
    /// then to <see cref="DefaultApiUrl"/>.
    /// </summary>
    public static string ResolveUrl(this ServicesSchema schema, Func<ServicesSchema, string?> serviceUrlSelector)
    {
        string? url = serviceUrlSelector(schema);
        if (string.IsNullOrEmpty(url))
        {
            url = schema.DefaultUrl;
        }
        return string.IsNullOrEmpty(url) ? DefaultApiUrl : url;
    }
}
