using System.Net;
using System.Net.Http.Json;
using GreenCharge.API.Clients;
using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace GreenCharge.API.Tests.Integration.Endpoints;

// tests for the BestChargingWindow endpoint, which returns the best charging window based on the carbon intensity data.
public class BestChargingWindowEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly DateTimeOffset Midnight = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);

    private HttpClient CreateClient(ICarbonIntensityClient client) =>
        factory.WithWebHostBuilder(builder => builder
            .UseSetting("Database:MigrateOnStartup", "false")
            .ConfigureServices(services =>
        {
            services.RemoveAll<ICarbonIntensityClient>();
            services.AddSingleton(client);
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Midnight));
        })).CreateClient();

    private static CarbonIntensityData Slot(DateTimeOffset from, decimal wind) =>
        new(from, from.AddMinutes(30),
            [new GenerationMix("wind", wind), new GenerationMix("gas", 100 - wind)]);

    [Fact]
    public async Task ReturnsOkWithBestWindow()
    {
        var slots = Enumerable.Range(0, 4)
            .Select(i => Slot(Midnight.AddMinutes(30 * i), i == 2 || i == 3 ? 90 : 10))
            .ToList();

        var client = CreateClient(
            new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(slots)));

        // Act
        var response = await client.GetAsync("/api/best-charging-window?hours=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<BestChargingWindowResponse>();

        Assert.NotNull(body);
        Assert.Equal(Midnight.AddHours(1), body.From);
        Assert.Equal(90m, body.CleanEnergyPercentage);
    }

    [Theory]
    [InlineData("?hours=0")]
    [InlineData("?hours=7")]
    [InlineData("?hours=abc")]
    public async Task ReturnsBadRequestForInvalidHours(string query)
    {
        // Arrange
        var client = CreateClient(
            new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse([])));

        // Act
        var response = await client.GetAsync($"/api/best-charging-window{query}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
    }

    [Fact]
    public async Task ReturnsNotFoundWhenForecastIsEmpty()
    {
        // Arrange
        var client = CreateClient(
            new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse([])));

        // Act
        var response = await client.GetAsync("/api/best-charging-window?hours=2");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal("NO_CHARGING_WINDOW", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task ReturnsBadGatewayWhenUpstreamFails()
    {
        // Arrange
        var client = CreateClient(new ThrowingCarbonIntensityClient(
            new CarbonIntensityUnavailableException(new HttpRequestException("boom"))));

        // Act
        var response = await client.GetAsync("/api/best-charging-window?hours=2");

        // Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal("UPSTREAM_UNAVAILABLE", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task ValidationErrorCarriesCodeExtension()
    {
        // Arrange
        var client = CreateClient(
            new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse([])));

        // Act
        var response = await client.GetAsync("/api/best-charging-window?hours=9");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Equal("VALIDATION_ERROR", problem?.Extensions["code"]?.ToString());
        Assert.True(problem?.Errors.ContainsKey("Hours"));
    }
}
