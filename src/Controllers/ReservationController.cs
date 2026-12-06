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
    private const int UserIdMaxLength = 64;

    private string UserId
    {
        get
        {
            var userId = Request.Headers[UserIdHeader].ToString().Trim();

            if (userId.Length == 0)
                throw new InvalidUserIdException($"The {UserIdHeader} header is required.");

            if (userId.Length > UserIdMaxLength)
                throw new InvalidUserIdException(
                    $"The {UserIdHeader} header must be at most {UserIdMaxLength} characters long.");

            return userId;
        }
    }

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

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpDelete("{id:long}")]
    [EnableRateLimiting("default")]
    public async Task<IActionResult> Cancel(long id, CancellationToken ct)
    {
        await reservations.CancelAsync(UserId, id, ct);

        return NoContent();
    }

    [HttpGet("{id:long}")]
    [EnableRateLimiting("default")]
    public async Task<ActionResult<ReservationResponse>> GetById(long id, CancellationToken ct) =>
         Ok(await reservations.GetByIdAsync(UserId, id, ct));
}
