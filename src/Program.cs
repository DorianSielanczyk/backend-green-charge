using GreenCharge.API.Clients;
using GreenCharge.API.Configuration;
using GreenCharge.API.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Add services to the container.

builder.Services.AddControllers();

// Add swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddProblemDetails();

// Hybrid Cache
builder.Services.AddHybridCache();

// Option Builder
builder.Services
    .AddOptions<CarbonIntensityOptions>()
    .Bind(builder.Configuration.GetSection(CarbonIntensityOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Http Client + Resilience
builder.Services.AddHttpClient<CarbonIntensityClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<CarbonIntensityOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
})
.AddStandardResilienceHandler()
.Configure(builder.Configuration.GetSection($"{CarbonIntensityOptions.SectionName}:Resilience"));

// Rate Limiter
builder.Services.AddRateLimiter(options =>
    options.AddFixedWindowLimiter("default", limiter =>
    {
        limiter.PermitLimit = 60;
        limiter.Window = TimeSpan.FromMinutes(1);
    }));

builder.Services.AddScoped<ICarbonIntensityClient, CachedCarbonIntensityClient>();
builder.Services.AddScoped<IEnergyMixService, EnergyMixService>();

builder.Services.AddSingleton(TimeProvider.System);


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();           
}

app.UseHttpsRedirection();

app.UseSerilogRequestLogging();

app.UseRateLimiter();

app.UseExceptionHandler();

app.UseAuthorization();

app.MapControllers();

app.Run();
