namespace GreenCharge.API.DTOs;

public record BestChargingWindowResponse(
    DateTimeOffset From,
    DateTimeOffset To,
    decimal CleanEnergyPercentage);
