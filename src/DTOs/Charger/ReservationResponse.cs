namespace GreenCharge.API.DTOs;

public record ReservationResponse(
    long Id,
    long ChargerId,
    string ChargerName,
    string ChargerLocation,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
