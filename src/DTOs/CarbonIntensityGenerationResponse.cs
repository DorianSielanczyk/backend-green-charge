using System.Text.Json.Serialization;

namespace GreenCharge.API.DTOs
{
    public record CarbonIntensityGenerationResponse(
       [property: JsonPropertyName("data")] List<CarbonIntensityData> Data
   );

    public record CarbonIntensityData(
        [property: JsonPropertyName("from")] DateTimeOffset From,
        [property: JsonPropertyName("to")] DateTimeOffset To,
        [property: JsonPropertyName("generationmix")] List<GenerationMix> GenerationMix
    );

    public record GenerationMix(
        [property: JsonPropertyName("fuel")] string Fuel,
        [property: JsonPropertyName("perc")] decimal Percentage
    );
}
