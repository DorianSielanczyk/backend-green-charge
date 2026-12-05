using GreenCharge.API.Clients;
using GreenCharge.API.Configuration;
using GreenCharge.API.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services
    .AddOptions<CarbonIntensityOptions>()
    .Bind(builder.Configuration.GetSection(CarbonIntensityOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<ICarbonIntensityClient, CarbonIntensityClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<CarbonIntensityOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
});
builder.Services.AddScoped<IEnergyMixService, EnergyMixService>();

builder.Services.AddSingleton(TimeProvider.System);


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
