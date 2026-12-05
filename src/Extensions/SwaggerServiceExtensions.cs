namespace GreenCharge.API.Extensions;

public static class SwaggerServiceCollectionExtensions
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen();

        return services;
    }
}
