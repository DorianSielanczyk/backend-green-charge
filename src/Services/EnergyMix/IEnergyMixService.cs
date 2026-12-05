using GreenCharge.API.DTOs;

namespace GreenCharge.API.Services.EnergyMix
{
    public interface IEnergyMixService
    {
        Task<List<DailySummaryResponse>> GetDailySummariesAsync(CancellationToken ct = default);
    }
}