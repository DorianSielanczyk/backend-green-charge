using GreenCharge.API.DTOs;
using GreenCharge.API.ErrorHandling;
using GreenCharge.API.Services.Reservations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GreenCharge.API.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController(IReservationService reservations) : ControllerBase
{
    private const string UserIdHeader = "X-User-Id";

    private string UserId =>
        Request.Headers.TryGetValue(UserIdHeader, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.ToString()
            : throw new InvalidReservationException($"The {UserIdHeader} header is required.");

    [HttpGet]
    [EnableRateLimiting("default")]
    public async Task<ActionResult<IReadOnlyList<ReservationResponse>>> GetMine(
        CancellationToken ct) =>
        Ok(await reservations.GetForUserAsync(UserId, ct));

    [HttpPost]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ReservationResponse>> Create(
        [FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        var created = await reservations.CreateAsync(UserId, request, ct);

        return CreatedAtAction(nameof(GetMine), new { id = created.Id }, created);
    }

    [HttpDelete("{id:long}")]
    [EnableRateLimiting("default")]
    public async Task<IActionResult> Cancel(long id, CancellationToken ct)
    {
        await reservations.CancelAsync(UserId, id, ct);

        return NoContent();
    }
}
