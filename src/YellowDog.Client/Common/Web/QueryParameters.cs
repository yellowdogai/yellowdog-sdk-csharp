using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Turns a generated search DTO (or <see cref="SliceReference"/>) into query-string parameters:
/// every public property becomes a param named after its wire name, an <see cref="IRange{T}"/>-typed
/// property expands to "name.min"/"name.max", a collection repeats the param once per element,
/// and null/empty values are omitted.
/// </summary>
internal static class QueryParameters
{
    public static void AppendFrom(RequestUriBuilder uriBuilder, object searchObject)
    {
        foreach (PropertyInfo property in searchObject.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            object? value = property.GetValue(searchObject);
            if (value == null)
            {
                continue;
            }

            string name = WireName(property);

            if (value is string stringValue)
            {
                if (!string.IsNullOrEmpty(stringValue))
                {
                    uriBuilder.Param(name, stringValue);
                }
            }
            else if (TryGetRangeElementType(property.PropertyType, out _))
            {
                AppendRange(uriBuilder, name, value);
            }
            else if (value is IEnumerable enumerable)
            {
                uriBuilder.ParamEach(name, enumerable);
            }
            else
            {
                uriBuilder.Param(name, FormatScalar(value));
            }
        }
    }

    private static bool TryGetRangeElementType(Type propertyType, out Type? elementType)
    {
        foreach (Type candidate in propertyType.GetInterfaces())
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IRange<>))
            {
                elementType = candidate.GetGenericArguments()[0];
                return true;
            }
        }
        elementType = null;
        return false;
    }

    private static void AppendRange(RequestUriBuilder uriBuilder, string name, object rangeValue)
    {
        object? min = rangeValue.GetType().GetProperty("Min")?.GetValue(rangeValue);
        object? max = rangeValue.GetType().GetProperty("Max")?.GetValue(rangeValue);

        if (min != null)
        {
            uriBuilder.Param(name + ".min", FormatScalar(min));
        }
        if (max != null)
        {
            uriBuilder.Param(name + ".max", FormatScalar(max));
        }
    }

    private static string FormatScalar(object value)
    {
        return value switch
        {
            bool boolValue => boolValue ? "true" : "false",
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static string WireName(PropertyInfo property)
    {
        JsonPropertyNameAttribute? attribute = property.GetCustomAttribute<JsonPropertyNameAttribute>();
        if (attribute != null)
        {
            return attribute.Name;
        }

        return char.ToLowerInvariant(property.Name[0]) + property.Name[1..];
    }
}
