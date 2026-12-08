using Microsoft.AspNetCore.HttpOverrides;

namespace GreenCharge.API.Extensions.Registration;

public static class ForwardedHeadersServiceCollectionExtensions
{
    private const string ClientIpHeader = "CF-Connecting-IP";

    public static IServiceCollection AddProxyForwardedHeaders(
        this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("ForwardedHeaders:TrustCloudflareClientIp"))
        {
            return services;
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardedForHeaderName = ClientIpHeader;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
