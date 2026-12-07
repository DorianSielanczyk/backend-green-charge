using GreenCharge.API.DTOs;

namespace GreenCharge.API.Services.Reservations;

public interface IReservationService
{
    Task<ReservationResponse> CreateAsync(
        string userId, CreateReservationRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<ReservationResponse>> GetForUserAsync(
        string userId, CancellationToken ct = default);

    Task<ReservationResponse> GetByIdAsync(
        string userId, long reservationId, CancellationToken ct = default);

    Task CancelAsync(string userId, long reservationId, CancellationToken ct = default);

    Task<IReadOnlyList<ReservedSlotResponse>> GetReservedSlotsAsync(
       long chargerId, string? userId, CancellationToken ct = default);
}
