using System.Collections.Generic;
using System.Net;

namespace YellowDog.Client.Common.Web.Errors;

/// <summary>
/// Raised for a 5xx response, or any other unexpected non-success status.
/// </summary>
public sealed class ServerErrorException : ServiceClientException
{
    public ServerErrorException(HttpStatusCode httpStatusCode, string message, IReadOnlyList<string>? detail = null)
        : base(httpStatusCode, message, detail)
    {
    }
}
