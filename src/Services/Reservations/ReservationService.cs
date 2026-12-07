using GreenCharge.API.Data;
using GreenCharge.API.Data.Entities;
using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GreenCharge.API.Services.Reservations;

public class ReservationService(
    AppDbContext db,
    TimeProvider timeProvider,
    ILogger<ReservationService> logger) : IReservationService
{
    private static readonly TimeSpan StartTimeGranularity = TimeSpan.FromMinutes(30);
    private const int MaxActiveReservationsPerUser = 3;
    private const int BookingWindowDays = 3;

    public async Task<ReservationResponse> CreateAsync(
        string userId, CreateReservationRequest request, CancellationToken ct = default)
    {
        var chargerId = request.ChargerId!.Value;
        var startsAt = request.StartsAt!.Value.ToUniversalTime();
        var endsAt = startsAt.AddHours(request.Hours);
        var now = timeProvider.GetUtcNow();

        if (startsAt < now)
            throw new InvalidReservationException("A reservation cannot start in the past.");

        var bookingWindowEnd = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero)
            .AddDays(BookingWindowDays);

        if (startsAt >= bookingWindowEnd)
            throw new ReservationTooFarAheadException(BookingWindowDays);

        if (startsAt.UtcTicks % StartTimeGranularity.Ticks != 0)
            throw new InvalidReservationException(
                "A reservation must start on a full hour or half hour, for example 14:00 or 14:30.");

        var chargerExists = await db.Chargers
            .AnyAsync(charger => charger.Id == chargerId, ct);

        if (!chargerExists)
            throw new ChargerNotFoundException(chargerId);

        var activeReservations = await db.Reservations.CountAsync(
            reservation => reservation.UserId == userId && reservation.EndsAt > now, ct);

        if (activeReservations >= MaxActiveReservationsPerUser)
            throw new ReservationLimitReachedException(MaxActiveReservationsPerUser);

        var overlaps = await db.Reservations.AnyAsync(
            existing => existing.ChargerId == chargerId
                        && existing.StartsAt < endsAt
                        && startsAt < existing.EndsAt,
            ct);

        if (overlaps)
            throw new ReservationOverlapException();

        var reservation = new Reservation
        {
            ChargerId = chargerId,
            UserId = userId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            CreatedAt = timeProvider.GetUtcNow()
        };

        db.Reservations.Add(reservation);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            throw new ReservationOverlapException();
        }

        logger.LogInformation(
            "Reservation {ReservationId} created for charger {ChargerId} from {StartsAt} to {EndsAt}.",
            reservation.Id, reservation.ChargerId, startsAt, endsAt);

        return await GetByIdAsync(userId, reservation.Id, ct);
    }

    public async Task<IReadOnlyList<ReservationResponse>> GetForUserAsync(
        string userId, CancellationToken ct = default) =>
        await db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.UserId == userId)
            .OrderBy(reservation => reservation.StartsAt)
            .Select(reservation => new ReservationResponse(
                reservation.Id,
                reservation.ChargerId,
                reservation.Charger.Name,
                reservation.Charger.Location,
                reservation.StartsAt,
                reservation.EndsAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ReservedSlotResponse>> GetReservedSlotsAsync(
    long chargerId, string? userId, CancellationToken ct = default)
    {
        var chargerExists = await db.Chargers
            .AnyAsync(charger => charger.Id == chargerId, ct);

        if (!chargerExists)
            throw new ChargerNotFoundException(chargerId);

        var now = timeProvider.GetUtcNow();
        var bookingWindowEnd = GetBookingWindowEnd(now);

        return await db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.ChargerId == chargerId
                                  && reservation.EndsAt > now
                                  && reservation.StartsAt < bookingWindowEnd)
            .OrderBy(reservation => reservation.StartsAt)
            .Select(reservation => new ReservedSlotResponse(
                reservation.StartsAt,
                reservation.EndsAt,
                userId != null && reservation.UserId == userId))
            .ToListAsync(ct);
    }

    public async Task<ReservationResponse> GetByIdAsync(
        string userId, long reservationId, CancellationToken ct = default) =>
        await db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.Id == reservationId && reservation.UserId == userId)
            .Select(reservation => new ReservationResponse(
                reservation.Id,
                reservation.ChargerId,
                reservation.Charger.Name,
                reservation.Charger.Location,
                reservation.StartsAt,
                reservation.EndsAt))
            .FirstOrDefaultAsync(ct)
        ?? throw new ReservationNotFoundException(reservationId);

    public async Task CancelAsync(string userId, long reservationId, CancellationToken ct = default)
    {
        var reservation = await db.Reservations
            .FirstOrDefaultAsync(
                r => r.Id == reservationId && r.UserId == userId, ct)
            ?? throw new ReservationNotFoundException(reservationId);

        db.Reservations.Remove(reservation);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Reservation {ReservationId} cancelled.", reservationId);
    }

    private static DateTimeOffset GetBookingWindowEnd(DateTimeOffset now) =>
    new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddDays(BookingWindowDays);
}
