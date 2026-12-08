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

namespace GreenCharge.API.Tests.Integration.Endpoints.EnergyMixEndpoint;

// Integration tests for the EnergyMix endpoint, verifying its behavior with different scenarios and responses from the upstream service.
public class EnergyMixEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static HttpClient CreateClient(ICarbonIntensityClient fake) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder
                .UseSetting("Database:MigrateOnStartup", "false")
                .ConfigureServices(services =>
                {
                    services.RemoveAll<ICarbonIntensityClient>();
                    services.AddSingleton(fake);
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
                }))
            .CreateClient();

    [Fact]
    public async Task ReturnsOkWithSummaries()
    {
        // Arrange
        var from = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        var client = CreateClient(new FakeCarbonIntensityClient(
            new CarbonIntensityGenerationResponse(
            [
                new(from, from.AddMinutes(30), [new("wind", 70), new("gas", 30)]),
            ])));

        // Act
        var response = await client.GetAsync("/api/energy-mix/daily-summaries");

        // Assert 
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summaries = await response.Content.ReadFromJsonAsync<List<DailySummaryResponse>>();
        var summary = Assert.Single(summaries!);
        Assert.Equal(70m, summary.CleanEnergyPercentage);
    }

    [Fact]
    public async Task ReturnsBadGatewayWhenUpstreamFails()
    {
        // Arrange 
        var client = CreateClient(new ThrowingCarbonIntensityClient(
           new CarbonIntensityUnavailableException(new HttpRequestException("upstream down"))));

        // Act
        var response = await client.GetAsync("/api/energy-mix/daily-summaries");

        // Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("UPSTREAM_UNAVAILABLE", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task ReturnsNotFoundForUnknownRoute()
    {
        // Arrange
        var client = CreateClient(new FakeCarbonIntensityClient(
            new CarbonIntensityGenerationResponse([])));

        // Act
        var response = await client.GetAsync("/api/does-not-exist");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
