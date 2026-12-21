using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Builds a request-relative URI (path segments + query string) to be combined with a
/// <see cref="PlatformWebClient"/>'s base address. Named to avoid colliding with
/// <see cref="System.UriBuilder"/>.
/// </summary>
internal sealed class RequestUriBuilder
{
    private readonly List<string> segments = new();

    private readonly List<(string Name, string Value)> queryParameters = new();

    public RequestUriBuilder Path(params object[] pathSegments)
    {
        foreach (object segment in pathSegments)
        {
            segments.Add(Uri.EscapeDataString(ToInvariantString(segment) ?? string.Empty));
        }
        return this;
    }

    public RequestUriBuilder Param(string name, object? value)
    {
        if (value != null)
        {
            string? stringValue = ToInvariantString(value);
            if (!string.IsNullOrEmpty(stringValue))
            {
                queryParameters.Add((name, stringValue));
            }
        }
        return this;
    }

    /// <summary>
    /// Repeats the query parameter once per element - kept as a distinctly-named method (rather
    /// than a <see cref="Param(string, object)"/> overload taking <see cref="IEnumerable"/>)
    /// because <see cref="string"/> itself implements <see cref="IEnumerable"/>: an overload
    /// resolving on that would silently treat every string value as a sequence of characters.
    /// </summary>
    public RequestUriBuilder ParamEach(string name, IEnumerable? values)
    {
        if (values == null)
        {
            return this;
        }
        foreach (object? value in values)
        {
            Param(name, value);
        }
        return this;
    }

    private static string? ToInvariantString(object value)
    {
        return value switch
        {
            null => null,
            string s => s,
            bool boolValue => boolValue ? "true" : "false",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }

    internal string Build()
    {
        string path = string.Join("/", segments);

        if (queryParameters.Count == 0)
        {
            return path;
        }

        string query = string.Join("&", queryParameters.Select(p =>
                $"{Uri.EscapeDataString(p.Name)}={Uri.EscapeDataString(p.Value)}"));

        return path.Length == 0 ? "?" + query : $"{path}?{query}";
    }
}
