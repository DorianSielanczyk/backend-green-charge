using GreenCharge.API.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddApiDocumentation();
builder.Services.AddRateLimiting();
builder.Services.AddCarbonIntensity(builder.Configuration);
builder.Services.AddApplicationServices();

var app = builder.Build();

app.UseApiPipeline();
app.Run();
