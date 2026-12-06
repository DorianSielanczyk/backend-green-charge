using System.Text.Json;
using System.Text.Json.Serialization;

namespace GreenCharge.API.Serialization;

public sealed class StrictDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String
            || !reader.TryGetDateTimeOffset(out var value)
            || !reader.TryGetDateTime(out var dateTime)
            || dateTime.Kind == DateTimeKind.Unspecified)
        {
            throw new JsonException(
                "The value must be an ISO 8601 date and time with a time zone offset, for example 2026-12-06T14:30:00Z.");
        }

        return value;
    }

    public override void Write(
        Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
