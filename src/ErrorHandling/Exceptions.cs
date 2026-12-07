using System.Net;

namespace GreenCharge.API.ErrorHandling;

public sealed class InvalidChargingWindowRequestException(string message)
    : AppException("INVALID_CHARGING_WINDOW_REQUEST", message);

public sealed class NoChargingWindowException(string message)
    : AppException("NO_CHARGING_WINDOW", message)
{
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public sealed class CarbonIntensityUnavailableException(Exception innerException)
    : AppException(
        "UPSTREAM_UNAVAILABLE",
        "Could not reach the Carbon Intensity service. Please try again later.",
        innerException)
{
    public override int StatusCode => StatusCodes.Status502BadGateway;
}

public sealed class CarbonIntensityInvalidResponseException(Exception? innerException = null)
    : AppException(
        "UPSTREAM_INVALID_RESPONSE",
        "The Carbon Intensity service returned data in an unexpected format.",
        innerException)
{
    public override int StatusCode => StatusCodes.Status502BadGateway;
}

public sealed class CarbonIntensityRequestRejectedException(HttpStatusCode upstreamStatusCode)
    : AppException(
        "UPSTREAM_REQUEST_REJECTED",
        "The Carbon Intensity service rejected the request.",
        new HttpRequestException(
            $"Carbon Intensity responded {(int)upstreamStatusCode} ({upstreamStatusCode}).", null, upstreamStatusCode))
{
    public HttpStatusCode UpstreamStatusCode { get; } = upstreamStatusCode;

    public override int StatusCode => StatusCodes.Status502BadGateway;
}

public sealed class InvalidReservationException(string message)
    : AppException("INVALID_RESERVATION", message);

public sealed class ChargerNotFoundException(long chargerId)
    : AppException("CHARGER_NOT_FOUND", $"Charger {chargerId} does not exist.")
{
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public sealed class ReservationNotFoundException(long reservationId)
    : AppException("RESERVATION_NOT_FOUND", $"Reservation {reservationId} does not exist.")
{
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public sealed class ReservationOverlapException()
    : AppException("RESERVATION_OVERLAP",
        "This charger is already reserved for part of the selected time range.")
{
    public override int StatusCode => StatusCodes.Status409Conflict;
}

public sealed class InvalidUserIdException(string message)
    : AppException("INVALID_USER_ID", message);

public sealed class ReservationTooFarAheadException(int days)
    : AppException("RESERVATION_TOO_FAR_AHEAD",
        $"A reservation can start at most {days} days ahead, counting today.");

public sealed class ReservationLimitReachedException(int limit)
    : AppException("RESERVATION_LIMIT_REACHED",
        $"You can have at most {limit} active reservations.")
{
    public override int StatusCode => StatusCodes.Status409Conflict;
}
