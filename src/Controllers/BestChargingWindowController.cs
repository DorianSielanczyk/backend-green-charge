using GreenCharge.API.DTOs;
using GreenCharge.API.DTOs.BestChargingWindow;
using GreenCharge.API.Services.BestChargingWindow;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GreenCharge.API.Controllers;

[ApiController]
[Route("api/best-charging-window")]
[EnableRateLimiting("default")]
public class BestChargingWindowController(IBestChargingWindowService bestChargingWindow) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BestChargingWindowResponse>> GetBestChargingWindowAsync(
    [FromQuery] BestChargingWindowRequest request,
    CancellationToken ct)
    {
        var result = await bestChargingWindow.GetBestChargingWindowAsync(request.Hours, ct);

        return Ok(result);
    }
}
