using System.Threading.RateLimiting;
using GreenCharge.API.Configuration;

namespace GreenCharge.API.Extensions;

public static class RateLimitingServiceCollectionExtensions
{
    public static IServiceCollection AddRateLimiting(
        this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var options = configuration
            .GetSection(RateLimitingOptions.SectionName)
            .Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            limiter.AddPolicy("default", PerClient(options.Read));
            limiter.AddPolicy("write", PerClient(options.Write));
        });

        return services;

        static Func<HttpContext, RateLimitPartition<string>> PerClient(RateLimitPolicyOptions policy) =>
            httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = policy.PermitLimit,
                    Window = policy.Window
                });
    }
}
