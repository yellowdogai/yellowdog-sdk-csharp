using System;
using System.Collections.Generic;
using System.Net;

namespace YellowDog.Client.Common.Web.Errors;

/// <summary>
/// Base type for every exception raised because a call to a YellowDog Platform service failed.
/// </summary>
public class ServiceClientException : Exception
{
    public HttpStatusCode HttpStatusCode { get; }

    public IReadOnlyList<string> Detail { get; }

    public ServiceClientException(HttpStatusCode httpStatusCode, string message, IReadOnlyList<string>? detail = null)
        : base(BuildMessage(message, detail))
    {
        HttpStatusCode = httpStatusCode;
        Detail = detail ?? Array.Empty<string>();
    }

    // Detail carries the server's per-field validation errors, which are far more useful than
    // the generic top-level message (e.g. "Request values are invalid") - folded into Message so
    // it survives default exception printing (ToString(), unhandled-exception output, logs),
    // which otherwise only shows the generic message and silently drops Detail.
    private static string BuildMessage(string message, IReadOnlyList<string>? detail)
    {
        return detail == null || detail.Count == 0
                ? message
                : $"{message}: {string.Join("; ", detail)}";
    }
}
