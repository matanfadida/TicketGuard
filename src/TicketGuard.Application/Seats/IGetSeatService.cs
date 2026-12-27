using TicketGuard.Application.ViewModel;

namespace TicketGuard.Application.Seats;

public interface IGetSeatService
{
    /// <summary>
    /// The seats that can be held right now in an event.
    /// Fails with NotFound if the event does not exist, and Conflict if it is not on sale.
    /// </summary>
    Task<Result<List<SeatsResult>>> GetAvailableSeatsAsync(int eventId, CancellationToken cancellationToken = default);
}
