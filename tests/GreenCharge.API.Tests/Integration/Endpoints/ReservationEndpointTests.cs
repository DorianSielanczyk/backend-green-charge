using System.Net;
using System.Net.Http.Json;
using GreenCharge.API.Data;
using GreenCharge.API.DTOs;
using GreenCharge.API.DTOs.Charger;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace GreenCharge.API.Tests.Integration.Endpoints;

public class ReservationEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly string Tomorrow10 = Now.AddDays(1).ToString("O");

    private static HttpClient CreateClient(string? userId = "alice")
    {
        var databaseName = Guid.NewGuid().ToString();

        var client = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll(typeof(Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<AppDbContext>));
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));

                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));

                using var scope = services.BuildServiceProvider().CreateScope();
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
            }))
            .CreateClient();

        if (userId is not null)
        {
            client.DefaultRequestHeaders.Add("X-User-Id", userId);
        }

        return client;
    }

    private static async Task<string?> ProblemCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())?.Extensions["code"]?.ToString();

    private static Task<HttpResponseMessage> Post(HttpClient client, object body) =>
        client.PostAsJsonAsync("/api/reservations", body);

    [Fact]
    public async Task ListsSeededChargers()
    {
        // Act
        var chargers = await CreateClient().GetFromJsonAsync<List<ChargerResponse>>("/api/chargers");

        // Assert
        Assert.Equal(4, chargers!.Count);
        Assert.All(chargers, c => Assert.StartsWith("London", c.Location));
    }

    [Fact]
    public async Task CreatesReservation()
    {
        // Act
        var response = await Post(CreateClient(), new { chargerId = 1, startsAt = Tomorrow10, hours = 2 });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ReservationResponse>();

        Assert.Equal(TimeSpan.FromHours(2), body!.EndsAt - body.StartsAt);
    }

    [Fact]
    public async Task ReturnsConflictForOverlap()
    {
        // Arrange
        var client = CreateClient();
        await Post(client, new { chargerId = 1, startsAt = Tomorrow10, hours = 2 });

        // Act
        var response = await Post(client, new { chargerId = 1, startsAt = Tomorrow10, hours = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("RESERVATION_OVERLAP", await ProblemCode(response));
    }

    [Theory]
    [InlineData("""{"chargerId":1,"startsAt":"2026-12-06T10:00:00Z","hours":0}""")]
    [InlineData("""{"chargerId":1,"startsAt":"2026-12-06T10:00:00Z","hours":7}""")]
    [InlineData("""{"startsAt":"2026-12-06T10:00:00Z","hours":1}""")]
    [InlineData("""{"chargerId":1,"hours":1}""")]
    public async Task ReturnsValidationErrorForBadBody(string json)
    {
        // Act
        var response = await CreateClient().PostAsync("/api/reservations",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_ERROR", await ProblemCode(response));
    }

    [Fact]
    public async Task ReturnsBadRequestForPastStart()
    {
        // Act
        var response = await Post(CreateClient(), new { chargerId = 1, startsAt = Now.AddHours(-1), hours = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_RESERVATION", await ProblemCode(response));
    }

    [Fact]
    public async Task ReturnsNotFoundForUnknownCharger()
    {
        // Act
        var response = await Post(CreateClient(), new { chargerId = 999, startsAt = Tomorrow10, hours = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CHARGER_NOT_FOUND", await ProblemCode(response));
    }

    [Fact]
    public async Task ReturnsBadRequestWithoutUserHeader()
    {
        // Act
        var response = await CreateClient(userId: null).GetAsync("/api/reservations");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CancelReturnsNoContentForOwnAndNotFoundForOthers()
    {
        // Arrange
        var alice = CreateClient("alice");
        var created = await (await Post(alice, new { chargerId = 1, startsAt = Tomorrow10, hours = 1 }))
            .Content.ReadFromJsonAsync<ReservationResponse>();

        // Act
        alice.DefaultRequestHeaders.Remove("X-User-Id");
        alice.DefaultRequestHeaders.Add("X-User-Id", "bob");
        var asBob = await alice.DeleteAsync($"/api/reservations/{created!.Id}");

        alice.DefaultRequestHeaders.Remove("X-User-Id");
        alice.DefaultRequestHeaders.Add("X-User-Id", "alice");
        var asAlice = await alice.DeleteAsync($"/api/reservations/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, asBob.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, asAlice.StatusCode);
    }
}
