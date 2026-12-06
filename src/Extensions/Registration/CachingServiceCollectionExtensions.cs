using GreenCharge.API.Configuration;
using Microsoft.Extensions.Caching.Hybrid;

namespace GreenCharge.API.Extensions.Registration;

public static class CachingServiceCollectionExtensions
{
    public static IServiceCollection AddCaching(
        this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var options = configuration
            .GetSection(CacheOptions.SectionName)
            .Get<CacheOptions>() ?? new CacheOptions();

        services.AddHybridCache(cache =>
        {
            cache.MaximumPayloadBytes = options.MaximumPayloadBytes;
            cache.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = options.Expiration,
                LocalCacheExpiration = options.Expiration
            };
        });

        return services;
    }
}
