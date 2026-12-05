using GreenCharge.API.Configuration;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.BestChargingWindow;
using GreenCharge.API.Services.EnergyMix;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Hybrid;

namespace GreenCharge.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen();

        return services;
    }

    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
            options.AddFixedWindowLimiter("default", limiter =>
            {
                limiter.PermitLimit = 60;
                limiter.Window = TimeSpan.FromMinutes(1);
            }));

        return services;
    }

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

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEnergyMixService, EnergyMixService>();
        services.AddScoped<IBestChargingWindowService, BestChargingWindowService>();
        services.AddSingleton(TimeProvider.System);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
