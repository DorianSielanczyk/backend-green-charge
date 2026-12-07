using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.BestChargingWindow;
using GreenCharge.API.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace GreenCharge.API.Tests.Unit.Services;

// tests for BestChargingWindowService, which is the service that calculates the best charging window based on the carbon intensity data.
public class BestChargingWindowServiceTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);

    private static CarbonIntensityData Slot(DateTimeOffset from, decimal windPercentage) =>
        new(from, from.AddMinutes(30),
        [
            new GenerationMix("wind", windPercentage),
            new GenerationMix("gas", 100 - windPercentage)
        ]);

    private static List<CarbonIntensityData> Slots(DateTimeOffset start, params decimal[] wind) =>
        [.. wind.Select((w, i) => Slot(start.AddMinutes(30 * i), w))];

    private static BestChargingWindowService CreateSut(
        List<CarbonIntensityData> slots, DateTimeOffset? now = null)
    {
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(slots));

        return new BestChargingWindowService(
            NullLogger<BestChargingWindowService>.Instance,
            client,
            new FakeTimeProvider(now ?? Midnight));
    }

    [Fact]
    public async Task PicksWindowWithHighestCleanAverage()
    {
        // Arrange
        var sut = CreateSut(Slots(Midnight, 10, 20, 80, 90, 30, 40));

        // Act
        var result = await sut.GetBestChargingWindowAsync(1);

        // Assert
        Assert.Equal(Midnight.AddHours(1), result.From);
        Assert.Equal(Midnight.AddHours(2), result.To);
        Assert.Equal(85m, result.CleanEnergyPercentage);
    }

    [Fact]
    public async Task ReturnsEarliestWindowOnTie()
    {
        // Arrange 
        var sut = CreateSut(Slots(Midnight, 50, 50, 10, 50, 50));

        // Act
        var result = await sut.GetBestChargingWindowAsync(1);

        // Assert 
        Assert.Equal(Midnight, result.From);
    }

    [Fact]
    public async Task UsesTwoSlotsPerRequestedHour()
    {
        // Arrange 
        var sut = CreateSut(Slots(Midnight, 10, 10, 90, 90, 90, 90, 10, 10));

        // Act
        var result = await sut.GetBestChargingWindowAsync(2);

        // Assert 
        Assert.Equal(Midnight.AddHours(1), result.From);
        Assert.Equal(Midnight.AddHours(3), result.To);
        Assert.Equal(TimeSpan.FromHours(2), result.To - result.From);
    }

    [Fact]
    public async Task SkipsWindowThatSpansAGapInTheData()
    {
        // Arrange
        List<CarbonIntensityData> slots =
        [
            Slot(Midnight, 10),
            Slot(Midnight.AddMinutes(30), 90),
            Slot(Midnight.AddMinutes(90), 90),
            Slot(Midnight.AddMinutes(120), 20)
        ];

        var sut = CreateSut(slots);

        // Act
        var result = await sut.GetBestChargingWindowAsync(1);

        // Assert
        Assert.Equal(Midnight.AddMinutes(90), result.From);
        Assert.Equal(55m, result.CleanEnergyPercentage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public async Task RejectsHoursOutsideOneToSix(int hours)
    {
        // Arrange
        var sut = CreateSut(Slots(Midnight, 50, 50));

        // Act + Assert 
        await Assert.ThrowsAsync<InvalidChargingWindowRequestException>(
            () => sut.GetBestChargingWindowAsync(hours));
    }

    [Fact]
    public async Task ThrowsWhenForecastHasTooFewSlots()
    {
        // Arrange 
        var sut = CreateSut(Slots(Midnight, 50, 50));

        // Act + Assert
        await Assert.ThrowsAsync<NoChargingWindowException>(
            () => sut.GetBestChargingWindowAsync(6));
    }

    [Fact]
    public async Task ThrowsOnEmptyForecast()
    {
        // Arrange
        var sut = CreateSut([]);

        // Act + Assert
        await Assert.ThrowsAsync<NoChargingWindowException>(
            () => sut.GetBestChargingWindowAsync(1));
    }

    [Fact]
    public async Task CountsBiomassAsCleanEnergy()
    {
        // Arrange 
        List<CarbonIntensityData> slots =
        [
            new(Midnight, Midnight.AddMinutes(30),
                [new GenerationMix("biomass", 30), new GenerationMix("coal", 70)]),
            new(Midnight.AddMinutes(30), Midnight.AddHours(1),
                [new GenerationMix("biomass", 30), new GenerationMix("coal", 70)])
        ];

        var sut = CreateSut(slots);

        // Act
        var result = await sut.GetBestChargingWindowAsync(1);

        // Assert
        Assert.Equal(30m, result.CleanEnergyPercentage);
    }

    [Fact]
    public async Task RoundsAverageToTwoDecimals()
    {
        // Arrange 
        var sut = CreateSut(Slots(Midnight, 10, 20, 20, 10, 10, 10));

        // Act
        var result = await sut.GetBestChargingWindowAsync(3);

        // Assert
        Assert.Equal(13.33m, result.CleanEnergyPercentage);
    }

    [Fact]
    public async Task WindowMayCrossMidnight()
    {
        // Arrange 
        var evening = Midnight.AddHours(23);
        var sut = CreateSut(Slots(evening, 10, 90, 90, 10), now: evening);

        // Act
        var result = await sut.GetBestChargingWindowAsync(1);

        // Assert
        Assert.Equal(evening.AddMinutes(30), result.From);
        Assert.Equal(evening.AddMinutes(90), result.To);
        Assert.NotEqual(result.From.Day, result.To.Day);
    }

    [Fact]
    public async Task StartsAtNextSlotBoundaryAndLooksFortyEightHoursAhead()
    {
        // Arrange
        var client = new FakeCarbonIntensityClient(new CarbonIntensityGenerationResponse(
            Slots(Midnight.AddMinutes(30), 50, 50)));

        var sut = new BestChargingWindowService(
            NullLogger<BestChargingWindowService>.Instance,
            client,
            new FakeTimeProvider(Midnight.AddMinutes(17)));

        // Act
        await sut.GetBestChargingWindowAsync(1);

        // Assert
        Assert.Equal(Midnight.AddMinutes(30), client.RequestedFrom);
        Assert.Equal(Midnight.AddMinutes(30).AddHours(48), client.RequestedTo);
    }
}
