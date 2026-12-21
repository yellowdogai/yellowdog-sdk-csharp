using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Reads and writes <see cref="TimeSpan"/> as an ISO-8601 duration (e.g. "PT1.5S"), the format used for Java
/// Durations on the wire. Plain JSON numbers are accepted on read as a number of seconds, and so are
/// "hh:mm:ss" strings. The nullable form is handled by System.Text.Json automatically.
/// </summary>
internal sealed class TimeSpanJsonConverter : JsonConverter<TimeSpan>
{
    public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return TimeSpan.FromSeconds(reader.GetDouble());

        string? value = reader.GetString();
        if (string.IsNullOrWhiteSpace(value))
            throw new JsonException("Cannot convert an empty value to TimeSpan");

        try
        {
            return value.StartsWith('P') || value.StartsWith("-P", StringComparison.Ordinal)
                ? XmlConvert.ToTimeSpan(value)
                : TimeSpan.Parse(value, CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw new JsonException($"Cannot convert '{value}' to TimeSpan", e);
        }
    }

    public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) =>
        writer.WriteStringValue(XmlConvert.ToString(value));
}
