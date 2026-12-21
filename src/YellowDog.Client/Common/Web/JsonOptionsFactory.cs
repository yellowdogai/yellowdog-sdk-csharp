using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YellowDog.Client.Common.Web;

internal static class JsonOptionsFactory
{
    /// <summary>
    /// The shared JSON configuration used for every request/response body. Every generated model property carries
    /// an explicit [JsonPropertyName] with its wire name. The camelCase naming policy agrees with those names, so it
    /// changes nothing for them. Polymorphism and enum wire-formatting are handled by attributes on the generated
    /// model types too. The only converter registered here is for TimeSpan durations.
    /// </summary>
    public static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            // The platform treats a missing field as null, so requests leave nulls out, as the Python SDK does.
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { IgnoreRequiredOnRead } }
        };
        options.Converters.Add(new TimeSpanJsonConverter());
        return options;
    }

    // `required` makes callers set a field when they build a request. A response without it must still be read, so a
    // field the server leaves out, or a wrong `required` from the generator, doesn't fail at run time.
    private static void IgnoreRequiredOnRead(JsonTypeInfo typeInfo)
    {
        foreach (JsonPropertyInfo property in typeInfo.Properties)
        {
            property.IsRequired = false;
        }
    }
}
