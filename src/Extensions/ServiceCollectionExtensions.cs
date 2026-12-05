using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.BestChargingWindow;
using GreenCharge.API.Services.Chargers;
using GreenCharge.API.Services.EnergyMix;
using GreenCharge.API.Services.Reservations;

namespace GreenCharge.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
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
