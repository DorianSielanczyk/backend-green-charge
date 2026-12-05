using GreenCharge.API.DTOs;
using System.Globalization;

namespace GreenCharge.API.Clients
{
    public class CarbonIntensityClient(HttpClient httpClient) : ICarbonIntensityClient
    {
        private const string DateFormat = "yyyy-MM-ddTHH:mmZ";

        public async Task<CarbonIntensityGenerationResponse> GetGenerationAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
        {
            var url = $"generation/{Format(from)}/{Format(to)}";

            var response = await httpClient
                 .GetFromJsonAsync<CarbonIntensityGenerationResponse>(url, ct);

            return response ?? throw new HttpRequestException("Failed to get carbon intensity data.");
        }

        private static string Format(DateTimeOffset value) =>
            value.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
