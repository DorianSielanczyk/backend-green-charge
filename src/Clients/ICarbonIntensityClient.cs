using GreenCharge.API.DTOs;

namespace GreenCharge.API.Clients
{
    public interface ICarbonIntensityClient
    {
        Task<CarbonIntensityGenerationResponse> GetGenerationAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
    }
}