namespace GreenCharge.API.Extensions.Registration;

public static class StrictCorsExtensions
{
    public const string PolicyName = "StrictCorsPolicy";

    public static IServiceCollection AddStrictCors(
        this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        services.AddCors(options =>
            options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(allowedOrigins)
                .WithMethods("GET", "POST", "DELETE")
                .WithHeaders("Content-Type", "X-User-Id")));

        return services;
    }
}
