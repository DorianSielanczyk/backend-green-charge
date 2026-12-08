using GreenCharge.API.Clients;
using GreenCharge.API.Common;
using GreenCharge.API.DTOs;
using GreenCharge.API.Enums;

namespace GreenCharge.API.Services.EnergyMix
{
    public class EnergyMixService(ICarbonIntensityClient carbonIntensityClient, TimeProvider timeProvider) : IEnergyMixService
    {
        public async Task<List<DailySummaryResponse>> GetDailySummariesAsync(
            CancellationToken ct = default)
        {
            var (from, to) = GetForecastWindow();

            var response = await carbonIntensityClient.GetGenerationAsync(from, to, ct);

            if (response.Data is null or []) return [];

            return response.Data
                .Where(interval => interval.From >= from && interval.From < to)
                .GroupBy(interval => UkTime.DateOf(interval.From))
                .OrderBy(dayGroup => dayGroup.Key)
                .Select(CalculateDailySummary)
                .ToList();
        }

        private static DailySummaryResponse CalculateDailySummary(IGrouping<DateOnly, CarbonIntensityData> dayGroup)
        {
            var intervalCount = dayGroup.Count();

            var fuelAverages = dayGroup
                .SelectMany(interval => interval.GenerationMix ?? [])
                .GroupBy(mix => mix.Fuel)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(mix => mix.Percentage) / intervalCount);

            var cleanEnergyPercentage = Math.Round(
                fuelAverages
                    .Where(fuel => CleanEnergy.IsClean(fuel.Key))
                    .Sum(fuel => fuel.Value),
                2);

            var dailyMix = fuelAverages.ToDictionary(
                fuel => fuel.Key,
                fuel => Math.Round(fuel.Value, 2));

            var isComplete = intervalCount >= ExpectedIntervalCount(dayGroup.Key);

            return new DailySummaryResponse(
                dayGroup.Key, cleanEnergyPercentage, dailyMix, intervalCount, isComplete);
        }

        private static int ExpectedIntervalCount(DateOnly day) =>
            (int)((UkTime.StartOfDay(day.AddDays(1)) - UkTime.StartOfDay(day)).TotalMinutes / 30);

        private (DateTimeOffset From, DateTimeOffset To) GetForecastWindow()
        {
            var today = UkTime.DateOf(timeProvider.GetUtcNow());

            return (UkTime.StartOfDay(today), UkTime.StartOfDay(today.AddDays(3)));
        }
    }
}
