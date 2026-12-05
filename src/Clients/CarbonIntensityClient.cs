using System.Globalization;
using System.Text.Json;
using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using Polly;

namespace GreenCharge.API.Clients;

public class CarbonIntensityClient(HttpClient httpClient, ILogger<CarbonIntensityClient> logger) : ICarbonIntensityClient
{
    private const string DateFormat = "yyyy-MM-ddTHH:mmZ";

    public async Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var url = $"generation/{Format(from)}/{Format(to)}";

        logger.LogInformation("Fetching generation mix from Carbon Intensity: {Url}", url);

        CarbonIntensityGenerationResponse? response;

        try
        {
            response = await httpClient.GetFromJsonAsync<CarbonIntensityGenerationResponse>(url, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException         
                                       or ExecutionRejectedException   
                                       or TaskCanceledException)       
        {
            logger.LogWarning(ex, "Carbon Intensity request failed for {Url}", url);
            throw new CarbonIntensityUnavailableException(ex);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            logger.LogWarning(ex, "Carbon Intensity returned an unreadable response for {Url}", url);
            throw new CarbonIntensityInvalidResponseException(ex);
        }

        if (response is null)
        {
            logger.LogWarning("Carbon Intensity returned an empty response for {Url}", url);
            throw new CarbonIntensityInvalidResponseException();
        }

        logger.LogInformation("Received {Count} intervals", response.Data?.Count ?? 0);

        return response;
    }

    private static string Format(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
}
