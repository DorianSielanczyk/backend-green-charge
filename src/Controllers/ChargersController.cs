using GreenCharge.API.DTOs;
using GreenCharge.API.DTOs.Charger;
using GreenCharge.API.Extensions;
using GreenCharge.API.Services.Chargers;
using GreenCharge.API.Services.Reservations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GreenCharge.API.Controllers;

[ApiController]
[Route("api/chargers")]
[EnableRateLimiting("default")]
public class ChargersController(IChargerService chargers, IReservationService reservations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChargerResponse>>> GetAll(CancellationToken ct) =>
        Ok(await chargers.GetAllAsync(ct));

    [HttpGet("{id:long}/reserved-slots")]
    public async Task<ActionResult<IReadOnlyList<ReservedSlotResponse>>> GetReservedSlots(
        long id,
        [FromHeader(Name = ApiHeaders.UserId)] string? userId,
        CancellationToken ct) =>
        Ok(await reservations.GetReservedSlotsAsync(
            id, string.IsNullOrWhiteSpace(userId) ? null : userId.Trim(), ct));
}
