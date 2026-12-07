using GreenCharge.API.Clients;
using GreenCharge.API.DTOs;

namespace GreenCharge.API.Tests.Fakes;

// Fake implementation of ICarbonIntensityClient that returns a predefined response for testing purposes.

public class FakeCarbonIntensityClient(CarbonIntensityGenerationResponse response) : ICarbonIntensityClient
{
    public DateTimeOffset? RequestedFrom { get; private set; }
    public DateTimeOffset? RequestedTo { get; private set; }

    public Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        RequestedFrom = from;
        RequestedTo = to;
        return Task.FromResult(response);
    }
}
