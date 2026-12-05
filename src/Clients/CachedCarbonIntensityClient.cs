using GreenCharge.API.DTOs;
using Microsoft.Extensions.Caching.Hybrid;

namespace GreenCharge.API.Clients;

public class CachedCarbonIntensityClient(
    CarbonIntensityClient inner,
    HybridCache cache,
    ILogger<CachedCarbonIntensityClient> logger) : ICarbonIntensityClient
{
    private static readonly HybridCacheEntryOptions CacheOptions =
        new() { Expiration = TimeSpan.FromMinutes(30) };

    public async Task<CarbonIntensityGenerationResponse> GetGenerationAsync(
          DateTimeOffset from,
          DateTimeOffset to,
          CancellationToken ct = default)
    {
        var key = $"generation:{from:yyyyMMddHHmm}:{to:yyyyMMddHHmm}";

        logger.LogInformation("Looking up cache for key {Key}", key);

        return await cache.GetOrCreateAsync(
            key,
            async token => await inner.GetGenerationAsync(from, to, token),
            CacheOptions,
            cancellationToken: ct);
    }

}