using Microsoft.AspNetCore.Mvc;
using TicketGuard.Application.ViewModel;

namespace TicketGuard.Api.Common;

/// <summary>One place that turns a service error into an HTTP response, shared by all controllers.</summary>
public static class ErrorResults
{
    public static IActionResult ToActionResult(this ControllerBase controller, Error error) => error.Type switch
    {
        ErrorType.NotFound => controller.NotFound(new { error = error.Message }),
        ErrorType.Conflict => controller.Conflict(new { error = error.Message }),
        ErrorType.Validation => controller.BadRequest(new { error = error.Message }),
        _ => controller.StatusCode(StatusCodes.Status500InternalServerError)
    };
}
