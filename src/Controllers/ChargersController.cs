using GreenCharge.API.DTOs.Charger;
using GreenCharge.API.Services.Chargers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GreenCharge.API.Controllers;

[ApiController]
[Route("api/chargers")]
[EnableRateLimiting("default")]
public class ChargersController(IChargerService chargers) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChargerResponse>>> GetAll(CancellationToken ct) =>
        Ok(await chargers.GetAllAsync(ct));
}
