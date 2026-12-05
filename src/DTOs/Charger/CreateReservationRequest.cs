using System.ComponentModel.DataAnnotations;

namespace GreenCharge.API.DTOs;

public record CreateReservationRequest
{
    [Required]
    public long? ChargerId { get; init; }

    [Required]
    public DateTimeOffset? StartsAt { get; init; }

    [Range(1, 6)]
    public int Hours { get; init; }
}
