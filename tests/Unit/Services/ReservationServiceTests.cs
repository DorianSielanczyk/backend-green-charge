using GreenCharge.API.Data;
using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using GreenCharge.API.Data.Entities;

namespace GreenCharge.API.Tests.Unit.Services;

public class ReservationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Tomorrow10 = Now.AddDays(1);

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        return db;
    }

    private static ReservationService CreateSut(AppDbContext db) =>
        new(db, new FakeTimeProvider(Now), NullLogger<ReservationService>.Instance);

    private static CreateReservationRequest Request(long chargerId, DateTimeOffset startsAt, int hours = 1) =>
        new() { ChargerId = chargerId, StartsAt = startsAt, Hours = hours };

    [Fact]
    public async Task CreatesReservationWithEndFromHours()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);

        // Act
        var result = await sut.CreateAsync("alice", Request(1, Tomorrow10, hours: 3));

        // Assert
        Assert.Equal(Tomorrow10, result.StartsAt);
        Assert.Equal(Tomorrow10.AddHours(3), result.EndsAt);
        Assert.Equal("GC-001", result.ChargerName);
        Assert.Single(db.Reservations);
    }

    [Fact]
    public async Task ConvertsStartToUtc()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        var localStart = new DateTimeOffset(2026, 12, 6, 11, 0, 0, TimeSpan.FromHours(1));

        // Act
        var result = await sut.CreateAsync("alice", Request(1, localStart));

        // Assert
        Assert.Equal(TimeSpan.Zero, result.StartsAt.Offset);
        Assert.Equal(Tomorrow10, result.StartsAt);
    }

    [Theory]
    [InlineData(-60)]
    [InlineData(15)]
    [InlineData(0.5)]
    public async Task RejectsInvalidStart(double minutesOffset)
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        var start = minutesOffset < 0 ? Now.AddMinutes(minutesOffset) : Tomorrow10.AddMinutes(minutesOffset);

        // Act + Assert
        await Assert.ThrowsAsync<InvalidReservationException>(
            () => sut.CreateAsync("alice", Request(1, start)));

        Assert.Empty(db.Reservations);
    }

    [Fact]
    public async Task RejectsStartWithMilliseconds()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);

        // Act + Assert
        await Assert.ThrowsAsync<InvalidReservationException>(
            () => sut.CreateAsync("alice", Request(1, Tomorrow10.AddMilliseconds(500))));
    }

    [Fact]
    public async Task ThrowsWhenChargerDoesNotExist()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);

        // Act + Assert
        await Assert.ThrowsAsync<ChargerNotFoundException>(
            () => sut.CreateAsync("alice", Request(999, Tomorrow10)));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(-1, 2)]
    [InlineData(-1, 4)]
    public async Task RejectsOverlapOnSameCharger(int startOffsetHours, int hours)
    {
        // Arrange 
        using var db = CreateDb();
        var sut = CreateSut(db);
        await sut.CreateAsync("alice", Request(1, Tomorrow10, hours: 2));

        // Act + Assert
        await Assert.ThrowsAsync<ReservationOverlapException>(
            () => sut.CreateAsync("bob", Request(1, Tomorrow10.AddHours(startOffsetHours), hours)));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(-1, 1)]
    public async Task AllowsBackToBackReservations(int startOffsetHours, int hours)
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        await sut.CreateAsync("alice", Request(1, Tomorrow10, hours: 2));

        // Act
        await sut.CreateAsync("bob", Request(1, Tomorrow10.AddHours(startOffsetHours), hours));

        // Assert
        Assert.Equal(2, db.Reservations.Count());
    }

    [Fact]
    public async Task AllowsSameTimeOnDifferentCharger()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        await sut.CreateAsync("alice", Request(1, Tomorrow10, hours: 2));

        // Act
        await sut.CreateAsync("bob", Request(2, Tomorrow10, hours: 2));

        // Assert
        Assert.Equal(2, db.Reservations.Count());
    }

    [Fact]
    public async Task ReturnsOnlyReservationsOfGivenUser()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        await sut.CreateAsync("alice", Request(1, Tomorrow10));
        await sut.CreateAsync("bob", Request(2, Tomorrow10));

        // Act
        var result = await sut.GetForUserAsync("alice");

        // Assert
        Assert.Equal(1, Assert.Single(result).ChargerId);
    }

    [Fact]
    public async Task CancelsOwnReservation()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        var created = await sut.CreateAsync("alice", Request(1, Tomorrow10));

        // Act
        await sut.CancelAsync("alice", created.Id);

        // Assert
        Assert.Empty(db.Reservations);
    }

    [Fact]
    public async Task CannotCancelSomeoneElsesReservation()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        var created = await sut.CreateAsync("alice", Request(1, Tomorrow10));

        // Act + Assert
        await Assert.ThrowsAsync<ReservationNotFoundException>(() => sut.CancelAsync("bob", created.Id));

        Assert.Single(db.Reservations);
    }

    private static Reservation NewReservation(
       long chargerId, string userId, DateTimeOffset startsAt, DateTimeOffset endsAt) =>
       new() { ChargerId = chargerId, UserId = userId, StartsAt = startsAt, EndsAt = endsAt, CreatedAt = Now };

    [Fact]
    public async Task ReturnsReservedSlotsOfChargerWithinBookingWindow()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        db.Reservations.AddRange(
            NewReservation(1, "alice", Now.AddHours(-3), Now.AddHours(-1)),
            NewReservation(1, "bob", Tomorrow10, Tomorrow10.AddHours(2)),
            NewReservation(2, "bob", Tomorrow10, Tomorrow10.AddHours(2)),
            NewReservation(1, "bob", Now.AddDays(5), Now.AddDays(5).AddHours(1)));
        await db.SaveChangesAsync();

        // Act
        var result = await sut.GetReservedSlotsAsync(1, userId: null);

        // Assert
        var slot = Assert.Single(result);
        Assert.Equal(Tomorrow10, slot.StartsAt);
        Assert.False(slot.IsMine);
    }

    [Fact]
    public async Task IncludesReservedSlotThatIsInProgress()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        db.Reservations.Add(NewReservation(1, "bob", Now.AddHours(-1), Now.AddHours(1)));
        await db.SaveChangesAsync();

        // Act
        var result = await sut.GetReservedSlotsAsync(1, userId: null);

        // Assert
        Assert.Single(result);
    }

    [Fact]
    public async Task MarksOwnReservedSlotsAsMine()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);
        db.Reservations.AddRange(
            NewReservation(1, "alice", Tomorrow10, Tomorrow10.AddHours(1)),
            NewReservation(1, "bob", Tomorrow10.AddHours(2), Tomorrow10.AddHours(3)));
        await db.SaveChangesAsync();

        // Act
        var result = await sut.GetReservedSlotsAsync(1, "alice");

        // Assert
        Assert.Equal(new[] { true, false }, result.Select(slot => slot.IsMine));
    }

    [Fact]
    public async Task ThrowsWhenChargerDoesNotExistForReservedSlots()
    {
        // Arrange
        using var db = CreateDb();
        var sut = CreateSut(db);

        // Act + Assert
        await Assert.ThrowsAsync<ChargerNotFoundException>(
            () => sut.GetReservedSlotsAsync(999, userId: null));
    }
}
