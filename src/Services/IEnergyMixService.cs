using GreenCharge.API.DTOs;

namespace GreenCharge.API.Services
{
    public interface IEnergyMixService
    {
        Task<List<DailySummaryResponse>> GetDailySummariesAsync(CancellationToken ct = default);
    }
}