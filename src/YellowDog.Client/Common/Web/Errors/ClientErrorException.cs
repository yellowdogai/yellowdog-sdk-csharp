using System.Collections.Generic;
using System.Net;

namespace YellowDog.Client.Common.Web.Errors;

/// <summary>
/// Raised for a 4xx response (other than 401 - see <see cref="NotAuthorisedException"/>).
/// </summary>
public sealed class ClientErrorException : ServiceClientException
{
    public ClientErrorException(HttpStatusCode httpStatusCode, string message, IReadOnlyList<string>? detail = null)
        : base(httpStatusCode, message, detail)
    {
    }
}
