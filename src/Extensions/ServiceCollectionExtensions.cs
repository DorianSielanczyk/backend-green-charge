using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.BestChargingWindow;
using GreenCharge.API.Services.EnergyMix;
using Microsoft.AspNetCore.RateLimiting;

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

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEnergyMixService, EnergyMixService>();
        services.AddScoped<IBestChargingWindowService, BestChargingWindowService>();
        services.AddSingleton(TimeProvider.System);
        services.AddHybridCache();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
