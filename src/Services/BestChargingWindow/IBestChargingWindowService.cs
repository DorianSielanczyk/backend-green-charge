using GreenCharge.API.DTOs;

namespace GreenCharge.API.Services.BestChargingWindow;

public interface IBestChargingWindowService
{
    Task<BestChargingWindowResponse> GetBestChargingWindowAsync(
          int hours,
          CancellationToken ct = default);
}
