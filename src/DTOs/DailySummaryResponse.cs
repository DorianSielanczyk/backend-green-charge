namespace GreenCharge.API.DTOs
{
    public record DailySummaryResponse(
 
        DateOnly Date,
        decimal CleanEnergyPercentage,
        Dictionary<string, decimal> AverageGenerationByFuel
    );
}
