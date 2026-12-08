using GreenCharge.API.Data;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Extensions.Registration;
using GreenCharge.API.Serialization;
using GreenCharge.API.Services.BestChargingWindow;
using GreenCharge.API.Services.Chargers;
using GreenCharge.API.Services.EnergyMix;
using GreenCharge.API.Services.Reservations;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace GreenCharge.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSerilog((serviceProvider, logger) => logger
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(serviceProvider)
            .Enrich.FromLogContext());

        services.AddControllers()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new StrictDateTimeOffsetConverter()))
            .ConfigureApiBehaviorOptions(options =>
                options.InvalidModelStateResponseFactory = ValidationProblemDetailsFactory.Create);

        services.AddApiDocumentation();
        services.AddProxyForwardedHeaders(configuration);
        services.AddRateLimiting(configuration);
        services.AddCaching(configuration);
        services.AddCarbonIntensity(configuration);
        services.AddStrictCors(configuration);
        services.AddApiProblemDetails();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default")));

        services
            .AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database");

        services.AddApplicationServices();

        return services;
    }

    private static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEnergyMixService, EnergyMixService>();
        services.AddScoped<IBestChargingWindowService, BestChargingWindowService>();
        services.AddScoped<IChargerService, ChargerService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddSingleton(TimeProvider.System);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
