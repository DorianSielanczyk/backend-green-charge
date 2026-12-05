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
    public async Task<ReservationResponse> CreateAsync(
        string userId, CreateReservationRequest request, CancellationToken ct = default)
    {
        var chargerId = request.ChargerId!.Value;
        var startsAt = request.StartsAt!.Value.ToUniversalTime();
        var endsAt = startsAt.AddHours(request.Hours);

        if (startsAt < timeProvider.GetUtcNow())
            throw new InvalidReservationException("A reservation cannot start in the past.");

        if (startsAt.Minute != 0 || startsAt.Second != 0)
            throw new InvalidReservationException("A reservation must start on a full hour.");

        if (startsAt.Ticks % TimeSpan.TicksPerHour != 0)
            throw new InvalidReservationException("A reservation must start on a full hour.");

        var chargerExists = await db.Chargers
            .AnyAsync(charger => charger.Id == request.ChargerId, ct);

        if (!chargerExists)
            throw new ChargerNotFoundException(chargerId);

        var overlaps = await db.Reservations.AnyAsync(
            existing => existing.ChargerId == request.ChargerId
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

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Reservation {ReservationId} created for charger {ChargerId} from {StartsAt} to {EndsAt}.",
            reservation.Id, reservation.ChargerId, startsAt, endsAt);

        return await GetByIdAsync(reservation.Id, ct);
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

    private async Task<ReservationResponse> GetByIdAsync(long id, CancellationToken ct) =>
        await db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.Id == id)
            .Select(reservation => new ReservationResponse(
                reservation.Id,
                reservation.ChargerId,
                reservation.Charger.Name,
                reservation.Charger.Location,
                reservation.StartsAt,
                reservation.EndsAt))
            .FirstAsync(ct);
}
