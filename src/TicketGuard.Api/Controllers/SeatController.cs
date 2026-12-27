using Microsoft.AspNetCore.Mvc;
using TicketGuard.Api.Common;
using TicketGuard.Application.Seats;

namespace TicketGuard.Api.Controllers;

[ApiController]
[Route("events/{eventId:int}/seats")]
public class SeatController(IGetSeatService getSeatService) : ControllerBase
{
    private const string AvailableStatus = "available";

    /// <summary>GET /events/{eventId}/seats?status=available</summary>
    [HttpGet]
    public async Task<IActionResult> Get(int eventId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        // status is required. Only "available" is supported for now; other values can be added later
        // without changing the route.
        if (!string.Equals(status, AvailableStatus, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = $"Query parameter 'status' is required. Supported values: {AvailableStatus}" });
        }

        var result = await getSeatService.GetAvailableSeatsAsync(eventId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : this.ToActionResult(result.Error!);
    }
}
