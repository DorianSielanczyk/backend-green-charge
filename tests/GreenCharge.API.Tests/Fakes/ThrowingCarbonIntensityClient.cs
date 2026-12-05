using GreenCharge.API.Clients;
using GreenCharge.API.DTOs;

namespace GreenCharge.API.Tests.Fakes;

// Fake implementation of ICarbonIntensityClient that throws a predefined exception for testing purposes.

public class ThrowingCarbonIntensityClient(Exception exception) : ICarbonIntensityClient
{
    public Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default) =>
        Task.FromException<CarbonIntensityGenerationResponse>(exception);
}
