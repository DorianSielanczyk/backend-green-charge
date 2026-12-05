using GreenCharge.API.DTOs;
using System.Globalization;

namespace GreenCharge.API.Clients
{
    public class CarbonIntensityClient(HttpClient httpClient, ILogger<CarbonIntensityClient> logger) : ICarbonIntensityClient
    {
        private const string DateFormat = "yyyy-MM-ddTHH:mmZ";

        public async Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
            DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
        {
            var url = $"generation/{Format(from)}/{Format(to)}";

            logger.LogInformation("Fetching generation mix from Carbon Intensity: {Url}", url);

            var response = await httpClient.GetFromJsonAsync<CarbonIntensityGenerationResponse>(url, ct);

            if (response is null)
            {
                logger.LogWarning("Carbon Intensity returned an empty response for {Url}", url);
                throw new HttpRequestException("Carbon Intensity API returned an empty response.");
            }

            logger.LogInformation("Received {Count} intervals", response.Data?.Count ?? 0);

            return response;
        }

        private static string Format(DateTimeOffset value) =>
            value.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
