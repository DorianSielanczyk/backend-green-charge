using GreenCharge.API.Data;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Extensions;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddControllers()
     .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ValidationProblemDetailsFactory.Create);

builder.Services.AddApiDocumentation();
builder.Services.AddRateLimiting(builder.Configuration);
builder.Services.AddCaching(builder.Configuration);
builder.Services.AddCarbonIntensity(builder.Configuration);
builder.Services.AddStrictCors(builder.Configuration);
builder.Services.AddApiProblemDetails();
builder.Services.AddApplicationServices();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");


var app = builder.Build();

app.UseApiPipeline();
app.Run();
