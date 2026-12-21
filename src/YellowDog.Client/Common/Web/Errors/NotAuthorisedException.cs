using System.Collections.Generic;
using System.Net;

namespace YellowDog.Client.Common.Web.Errors;

/// <summary>
/// Raised for a 401 Unauthorized response.
/// </summary>
public sealed class NotAuthorisedException : ServiceClientException
{
    public NotAuthorisedException(string message, IReadOnlyList<string>? detail = null)
        : base(HttpStatusCode.Unauthorized, message, detail)
    {
    }
}
