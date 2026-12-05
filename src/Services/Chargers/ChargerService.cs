using GreenCharge.API.Data;
using GreenCharge.API.DTOs.Charger;
using Microsoft.EntityFrameworkCore;

namespace GreenCharge.API.Services.Chargers;

public class ChargerService(AppDbContext db) : IChargerService
{
    public async Task<IReadOnlyList<ChargerResponse>> GetAllAsync(CancellationToken ct = default) =>
        await db.Chargers
            .AsNoTracking()
            .OrderBy(charger => charger.Name)
            .Select(charger => new ChargerResponse(charger.Id, charger.Name, charger.Location))
            .ToListAsync(ct);
}
