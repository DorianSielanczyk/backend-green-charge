using GreenCharge.API.DTOs;
using GreenCharge.API.Services.EnergyMix;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GreenCharge.API.Controllers
{
    [ApiController]
    [Route("api/energy-mix")]
    [EnableRateLimiting("default")]
    public class EnergyMixController(IEnergyMixService energyMixService) : ControllerBase
    {
        [HttpGet("daily-summaries")]
        public async Task<ActionResult<IEnumerable<DailySummaryResponse>>> GetDailySummariesAsync(CancellationToken ct)
        {
            return Ok(await energyMixService.GetDailySummariesAsync(ct));
        }
    }
}
