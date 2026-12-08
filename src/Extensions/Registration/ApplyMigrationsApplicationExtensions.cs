using GreenCharge.API.Data;
using Microsoft.EntityFrameworkCore;

namespace GreenCharge.API.Extensions.Registration;

public static class ApplyMigrationsApplicationExtensions
{
    public static WebApplication ApplyMigrations(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Database:MigrateOnStartup", true))
            return app;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!db.Database.IsRelational())
            return app;

        if (string.IsNullOrWhiteSpace(db.Database.GetConnectionString()))
        {
            app.Logger.LogWarning(
                "Skipping database migrations: connection string 'Default' is not set.");
            return app;
        }

        db.Database.Migrate();

        return app;
    }
}
