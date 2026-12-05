using System.ComponentModel.DataAnnotations;

namespace GreenCharge.API.DTOs.BestChargingWindow;

public record BestChargingWindowRequest
{
    [Range(1, 6, ErrorMessage = "Charging time must be between 1 and 6 hours.")]
    public int Hours { get; init; } = 1;
}
