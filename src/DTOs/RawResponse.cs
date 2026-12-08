using System.Text.Json.Serialization;

namespace GreenCharge.API.DTOs;

public sealed record RawResponse(
    [property: JsonPropertyName("data")] List<RawInterval?>? Data);

public sealed record RawInterval(
    [property: JsonPropertyName("from")] DateTimeOffset? From,
    [property: JsonPropertyName("to")] DateTimeOffset? To,
    [property: JsonPropertyName("generationmix")] List<RawMix?>? GenerationMix);

public sealed record RawMix(
    [property: JsonPropertyName("fuel")] string? Fuel,
    [property: JsonPropertyName("perc")] decimal? Percentage);
