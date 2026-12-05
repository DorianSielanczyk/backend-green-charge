using GreenCharge.API.DTOs.Charger;

namespace GreenCharge.API.Services.Chargers;

public interface IChargerService
{
    Task<IReadOnlyList<ChargerResponse>> GetAllAsync(CancellationToken ct = default);
}
