using System.Net;
using GreenCharge.API.Clients;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreenCharge.API.Tests.Unit.Clients;

// tests for CarbonIntensityClient, which is the low-level client that calls the Carbon Intensity API.
public class CarbonIntensityClientTests
{
    private static readonly DateTimeOffset From = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

    private const string ValidJson = """
        {"data":[{"from":"2026-12-05T00:00Z","to":"2026-12-05T00:30Z",
        "generationmix":[{"fuel":"wind","perc":40.0},{"fuel":"gas","perc":60.0}]}]}
        """;

    private static (CarbonIntensityClient Sut, StubHttpMessageHandler Handler) CreateSut(
        StubHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.carbonintensity.org.uk/")
        };

        return (new CarbonIntensityClient(httpClient, NullLogger<CarbonIntensityClient>.Instance),
                handler);
    }

    [Fact]
    public async Task BuildsUrlWithUtcTimestamps()
    {
        // Arrange
        var (sut, handler) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, ValidJson));

        // Act
        await sut.GetGenerationAsync(From, To);

        // Assert
        Assert.Contains("2026-12-05T00:00Z", handler.LastRequestUri!.ToString());
        Assert.Contains("2026-12-07T00:00Z", handler.LastRequestUri!.ToString());
    }

    [Fact]
    public async Task ConvertsNonUtcInputToUtcInUrl()
    {
        // Arrange - 01:00 w strefie +01:00 to 00:00 UTC
        var (sut, handler) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, ValidJson));
        var localFrom = new DateTimeOffset(2026, 12, 5, 1, 0, 0, TimeSpan.FromHours(1));

        // Act
        await sut.GetGenerationAsync(localFrom, To);

        // Assert
        Assert.Contains("2026-12-05T00:00Z", handler.LastRequestUri!.ToString());
    }

    [Fact]
    public async Task ParsesGenerationMix()
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, ValidJson));

        // Act
        var result = await sut.GetGenerationAsync(From, To);

        // Assert
        var slot = Assert.Single(result.Data!);

        Assert.Equal(new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero), slot.From);
        Assert.Equal(40m, slot.GenerationMix.Single(m => m.Fuel == "wind").Percentage);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task ThrowsUnavailableOnTransientStatus(HttpStatusCode status)
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(status, "{}"));

        // Act
        var ex = await Assert.ThrowsAsync<CarbonIntensityUnavailableException>(
            () => sut.GetGenerationAsync(From, To));

        // Assert - upstream status is kept
        var inner = Assert.IsType<HttpRequestException>(ex.InnerException);
        Assert.Equal(status, inner.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task ThrowsRequestRejectedOnClientErrorStatus(HttpStatusCode status)
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(status, "{}"));

        // Act
        var ex = await Assert.ThrowsAsync<CarbonIntensityRequestRejectedException>(
            () => sut.GetGenerationAsync(From, To));

        // Assert
        Assert.Equal(status, ex.UpstreamStatusCode);
        Assert.Equal("UPSTREAM_REQUEST_REJECTED", ex.Code);
    }

    [Fact]
    public async Task ThrowsUnavailableOnNetworkError()
    {
        // Arrange
        var (sut, _) = CreateSut(
            StubHttpMessageHandler.Throwing(new HttpRequestException("no route to host")));

        // Act + Assert
        await Assert.ThrowsAsync<CarbonIntensityUnavailableException>(
            () => sut.GetGenerationAsync(From, To));
    }

    [Fact]
    public async Task ThrowsUnavailableWhenResiliencePipelineRejects()
    {
        // Arrange 
        var (sut, _) = CreateSut(
            StubHttpMessageHandler.Throwing(new TaskCanceledException("timeout")));

        // Act + Assert
        await Assert.ThrowsAsync<CarbonIntensityUnavailableException>(
            () => sut.GetGenerationAsync(From, To));
    }

    [Fact]
    public async Task ThrowsInvalidResponseOnMalformedJson()
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, "{nope"));

        // Act + Assert
        await Assert.ThrowsAsync<CarbonIntensityInvalidResponseException>(
            () => sut.GetGenerationAsync(From, To));
    }

    [Fact]
    public async Task ThrowsInvalidResponseOnNullBody()
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, "null"));

        // Act + Assert
        await Assert.ThrowsAsync<CarbonIntensityInvalidResponseException>(
            () => sut.GetGenerationAsync(From, To));
    }

    [Fact]
    public async Task PropagatesCancellation()
    {
        // Arrange
        var (sut, _) = CreateSut(new StubHttpMessageHandler(HttpStatusCode.OK, ValidJson));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act + Assert 
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sut.GetGenerationAsync(From, To, cts.Token));
    }
}
