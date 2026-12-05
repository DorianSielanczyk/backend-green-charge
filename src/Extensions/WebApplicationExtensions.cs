using Serilog;

namespace GreenCharge.API.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseCors(CorsServiceCollectionExtensions.PolicyName);
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
