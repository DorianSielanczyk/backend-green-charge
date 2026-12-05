using GreenCharge.API.Clients;
using GreenCharge.API.DTOs;
using GreenCharge.API.Enums;
using GreenCharge.API.ErrorHandling;

namespace GreenCharge.API.Services.BestChargingWindow;

public class BestChargingWindowService(
    ILogger<BestChargingWindowService> logger,
    ICarbonIntensityClient client,
    TimeProvider timeProvider) : IBestChargingWindowService
{
    private const int ForecastDays = 2;
    private const int SlotsPerHour = 2;

    public async Task<BestChargingWindowResponse> GetBestChargingWindowAsync(
        int hours,
        CancellationToken ct = default)
    {
        if (hours is < 1 or > 6)
            throw new InvalidChargingWindowRequestException(
                "Charging time must be between 1 and 6 hours.");

        var now = RoundUpToSlot(timeProvider.GetUtcNow());
        var to = now.AddDays(ForecastDays);

        var response = await client.GetGenerationAsync(now, to, ct);

        var slots = (response?.Data ?? [])
            .Where(s => s.From >= now && s.To <= to)
            .OrderBy(s => s.From)
            .ToList();

        var best = FindBestWindow(slots, hours * SlotsPerHour);

        if (best is null)
        {
            logger.LogInformation(
                "No contiguous {Hours}h window found before {To} ({SlotCount} slots available).",
                hours, to, slots.Count);

            throw new NoChargingWindowException(
                $"No {hours}-hour charging window could be found in the available forecast.");
        }

        return best;
    }

    private static BestChargingWindowResponse? FindBestWindow(
        List<CarbonIntensityData> slots, int slotsNeeded)
    {
        BestChargingWindowResponse? best = null;

        for (var start = 0; start + slotsNeeded <= slots.Count; start++)
        {
            decimal sum = 0;
            var contiguous = true;

            for (var i = start; i < start + slotsNeeded; i++)
            {
                if (i > start && slots[i].From != slots[i - 1].To)
                {
                    contiguous = false;
                    break;
                }

                sum += CleanPercentage(slots[i]);
            }

            if (!contiguous)
                continue;

            var average = sum / slotsNeeded;

            if (best is null || average > best.CleanEnergyPercentage)
            {
                best = new BestChargingWindowResponse(
                    slots[start].From,
                    slots[start + slotsNeeded - 1].To,
                    Math.Round(average, 2));
            }
        }

        return best;
    }

    private static decimal CleanPercentage(CarbonIntensityData slot) =>
        slot.GenerationMix
            .Where(m => Enum.TryParse<CleanEnergySource>(m.Fuel, ignoreCase: true, out _))
            .Sum(m => m.Percentage);

    private static DateTimeOffset RoundUpToSlot(DateTimeOffset value)
    {
        var slotTicks = TimeSpan.FromMinutes(30).Ticks;
        var ticks = (value.UtcTicks + slotTicks - 1) / slotTicks * slotTicks;

        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}
