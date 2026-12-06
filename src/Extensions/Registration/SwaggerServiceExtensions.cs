namespace GreenCharge.API.Extensions.Registration;

public static class SwaggerServiceCollectionExtensions
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen();

        return services;
    }
}
