using System;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web;

internal static class ValidationUtils
{
    /// <summary>
    /// Throws if the given entity has no ID - i.e. it hasn't been added to the platform yet,
    /// so there's nothing a by-ID operation could act on.
    /// </summary>
    public static void CheckHasId(IIdentified identified) => CheckHasId(identified.Id);

    /// <summary>
    /// Overload for model types that carry an Id property but - unlike most - don't implement
    /// <see cref="IIdentified"/> (e.g. some polymorphic template interfaces).
    /// </summary>
    public static void CheckHasId(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("The entity must have an ID - it may not have been added to the platform yet.");
        }
    }
}
