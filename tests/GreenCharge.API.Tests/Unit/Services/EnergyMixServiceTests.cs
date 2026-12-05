using GreenCharge.API.Clients;
using GreenCharge.API.DTOs;
using GreenCharge.API.Services.EnergyMix;
using GreenCharge.API.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace GreenCharge.API.Tests.Unit.Services;

// Unit tests for the EnergyMixService, verifying its behavior in various scenarios and ensuring correct calculations of clean energy percentages.

public class EnergyMixServiceTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
    private static EnergyMixService CreateSut(ICarbonIntensityClient client) =>
        new(client, new FakeTimeProvider(Midnight.AddHours(10)));

    private static CarbonIntensityData Slot(DateTimeOffset from, params (string Fuel, decimal Percentage)[] mix) =>
        new(from, from.AddMinutes(30), mix.Select(m => new GenerationMix(m.Fuel, m.Percentage)).ToList());

    [Fact]
    public async Task SumsOnlyCleanSources()
    {
        // Arrange 
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(
        [
            Slot(Midnight, ("wind", 40m), ("gas", 50m), ("coal", 10m)),
        ]));
        var sut = CreateSut(client);

        // Act
        var result = await sut.GetDailySummariesAsync();

        // Assert 
        Assert.Equal(40, Assert.Single(result).CleanEnergyPercentage);
    }

    [Fact]
    public async Task AveragesAcrossSlotsWithinOneDay()
    {
        // Arrange 
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(
        [
            Slot(Midnight,                ("wind", 40m), ("gas", 60m)),
            Slot(Midnight.AddMinutes(30), ("wind", 60m), ("gas", 40m)),
        ]));
        var sut = CreateSut(client);

        // Act
        var result = await sut.GetDailySummariesAsync();

        // Assert
        var summary = Assert.Single(result);
        Assert.Equal(50, summary.CleanEnergyPercentage);
        Assert.Equal(new DateOnly(2026, 12, 5), summary.Date);
    }

    [Fact]
    public async Task GroupsSlotsIntoSeparateDays()
    {
        // Arrange 
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(
        [
            Slot(Midnight,            ("wind", 40m), ("gas", 60)),
            Slot(Midnight.AddDays(1), ("wind", 80m), ("gas", 20m)),
        ]));
        var sut = CreateSut(client);

        // Act
        var result = await sut.GetDailySummariesAsync();

        // Assert 
        Assert.Equal(2, result.Count);
        Assert.Equal(40, result[0].CleanEnergyPercentage);
        Assert.Equal(80, result[1].CleanEnergyPercentage);
    }

    [Fact]
    public async Task ReturnsEmptyListWhenApiHasNoData()
    {
        // Arrange 
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse([]));
        var sut = CreateSut(client);

        // Act
        var result = await sut.GetDailySummariesAsync();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task RequestsThreeDaysStartingAtUtcMidnight()
    {
        // Arrange
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse([]));
        var sut = CreateSut(client);

        // Act
        await sut.GetDailySummariesAsync();

        // Assert 
        Assert.Equal(Midnight, client.RequestedFrom);
        Assert.Equal(Midnight.AddDays(3), client.RequestedTo);
    }

    [Fact]
    public async Task PropagatesClientFailure()
    {
        // Arrange 
        var sut = CreateSut(new ThrowingCarbonIntensityClient(new HttpRequestException("boom")));

        // Act + Assert 
        await Assert.ThrowsAsync<HttpRequestException>(() => sut.GetDailySummariesAsync());
    }

    [Fact]
    public async Task TreatsFuelMissingFromIntervalAsZero()
    {
        // Arrange 
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(
        [
            Slot(Midnight,                ("solar", 40m), ("gas", 60m)),
            Slot(Midnight.AddMinutes(30), ("gas", 100m)),
        ]));

        var sut = CreateSut(client);

        // Act
        var result = await sut.GetDailySummariesAsync();

        // Assert
        var summary = Assert.Single(result);

        Assert.Equal(20m, summary.AverageGenerationByFuel["solar"]);
        Assert.Equal(20m, summary.CleanEnergyPercentage);
        Assert.Equal(2, summary.IntervalCount);
    }
}
