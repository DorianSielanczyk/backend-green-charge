using GreenCharge.API.DTOs;
using Microsoft.Extensions.Caching.Hybrid;

namespace GreenCharge.API.Clients;

public class CachedCarbonIntensityClient(
    CarbonIntensityClient inner,
    HybridCache cache) : ICarbonIntensityClient
{
    private static readonly HybridCacheEntryOptions CacheOptions =
        new() { Expiration = TimeSpan.FromMinutes(30) };

    public async Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default) =>
        await cache.GetOrCreateAsync(
            $"generation:{from:yyyyMMddHHmm}:{to:yyyyMMddHHmm}",
            async token => await inner.GetGenerationAsync(from, to, token),
            CacheOptions,
            cancellationToken: ct);
}