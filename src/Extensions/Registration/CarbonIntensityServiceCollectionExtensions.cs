using GreenCharge.API.Clients;
using GreenCharge.API.Configuration;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace GreenCharge.API.Extensions.Registration;

public static class CarbonIntensityServiceCollectionExtensions
{
    public static IServiceCollection AddCarbonIntensity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<CarbonIntensityOptions>()
            .Bind(configuration.GetSection(CarbonIntensityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<CarbonIntensityClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<CarbonIntensityOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
        })
        .AddStandardResilienceHandler()
        .Configure(configuration.GetSection($"{CarbonIntensityOptions.SectionName}:Resilience"));

        services.AddScoped<ICarbonIntensityClient, CachedCarbonIntensityClient>();

        return services;
    }
}
