using Microsoft.EntityFrameworkCore;
using TicketGuard.Application.Seats;
using TicketGuard.Application.ViewModel;
using TicketGuard.Domain.Events;
using TicketGuard.Infrastructure.Persistence;

namespace TicketGuard.Infrastructure.Seats;

public class GetSeatService(TicketGuardDbContext db, TimeProvider timeProvider) : IGetSeatService
{
    public async Task<Result<List<SeatsResult>>> GetAvailableSeatsAsync(int eventId, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        var evt = await db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

        if (evt is null)
        {
            return Result<List<SeatsResult>>.Fail(ErrorType.NotFound, "Event not found", 404);
        }

        if (!evt.IsOnSale(now))
        {
            return Result<List<SeatsResult>>.Fail(ErrorType.Conflict, "Event is not on sale", 409);
        }

        var seats = await db.EventSeats
            .Where(s => s.EventId == eventId)
            .Where(EventSeat.IsAvailableAt(now))
            .OrderBy(s => s.Seat.Section.Name)
            .ThenBy(s => s.Seat.Row)
            .ThenBy(s => s.Seat.Number)
            .Select(s => new SeatsResult(
                s.SeatId,
                s.Seat.Section.Name,
                s.Seat.Row,
                s.Seat.Number,
                s.Event.SectionPrices
                    .Where(p => p.SectionId == s.Seat.SectionId)
                    .Select(p => p.Price)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return Result<List<SeatsResult>>.Ok(seats);
    }
}
