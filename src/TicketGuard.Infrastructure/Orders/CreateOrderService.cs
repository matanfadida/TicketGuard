using Microsoft.EntityFrameworkCore;
using System.Data;
using TicketGuard.Application.Orders;
using TicketGuard.Application.Seats;
using TicketGuard.Application.ViewModel;
using TicketGuard.Domain.Events;
using TicketGuard.Domain.Orders;
using TicketGuard.Infrastructure.Persistence;

namespace TicketGuard.Infrastructure.Orders
{
    public class CreateOrderService(TicketGuardDbContext db, TimeProvider timeProvider) : ICreateOrderService
    {
        public async Task<Result<OrderCreationResult>> CreateOrderAsync(int eventId, string email, string phone,List<long> eventSeatIds, Guid holderId, CancellationToken cancellationToken = default)
        {
            var now = timeProvider.GetUtcNow();

            if(eventSeatIds == null || eventSeatIds.Count == 0)
            {
                return Result<OrderCreationResult>.Fail(ErrorType.Validation, "no seats requested");
            }

            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

            foreach (var r in new[] { $"z:{eventId}:e:{email}", $"z:{eventId}:p:{phone}", $"z:{eventId}:h:{holderId}" }.Order(StringComparer.Ordinal))
                await AcquireLockAsync(r, 5000, cancellationToken);

            var existingOrder = await db.Orders
                .Where(o => o.EventId == eventId && o.HolderId == holderId
                ).Where(Order.IsPendingOrProcessing())
                .Include(o => o.OrderSeats).ThenInclude(os => os.EventSeat).ThenInclude(es => es.Seat).ThenInclude(s => s.Section)
                .FirstOrDefaultAsync(cancellationToken);

            if(existingOrder != null)
            {
                await tx.RollbackAsync(cancellationToken);
                return Result<OrderCreationResult>.Ok(new OrderCreationResult(
                    existingOrder.Id,
                    existingOrder.Status,
                    existingOrder.Email,
                    existingOrder.Phone,
                    existingOrder.CreatedAt,
                    existingOrder.TotalPrice,
                    existingOrder.OrderSeats.Select(s => new SeatsResult(
                    (int)s.EventSeat.Id,
                    s.EventSeat.Seat.Section.Name,
                    s.EventSeat.Seat.Row,
                    s.EventSeat.Seat.Number,
                    s.Price)).ToList()
                    ));
            }

            var eventExists = await db.Events.FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

            if (eventExists == null)
            {
                return Result<OrderCreationResult>.Fail(ErrorType.NotFound, "event not found");
            }

            if(!eventExists.IsOnSale(now))
            {
                return Result<OrderCreationResult>.Fail(ErrorType.Conflict, "event is not on sale");
            }

            var newDeadline = now.AddMinutes(eventExists.PaymentExtensionMinutes);

            var extended = await db.EventSeats
                .Where(s => s.EventId == eventId
                         && eventSeatIds.Contains(s.Id)
                         && s.HeldByQueueEntryId == holderId
                         && s.Status == EventSeatStatus.Held
                         && s.HeldUntil > now)                      // still valid, checked inside the UPDATE
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.HeldUntil, newDeadline), cancellationToken);

            var requested = eventSeatIds.Distinct().ToList();

            if (extended != requested.Count)
            {
                var stillMine = await db.EventSeats
                    .Where(s => requested.Contains(s.Id)
                             && s.HeldByQueueEntryId == holderId
                             && s.Status == EventSeatStatus.Held
                             && s.HeldUntil > now)
                    .Select(s => s.Id)
                    .ToListAsync(cancellationToken);

                var lost = requested.Except(stillMine).ToList();
                await tx.RollbackAsync(cancellationToken);
                return Result<OrderCreationResult>.Fail(ErrorType.Conflict,$"Seats no longer available: {string.Join(", ", lost)}");
            }

            var alreadyPurchased = await db.Orders
                .Where(o => o.EventId == eventId && (o.Email == email || o.Phone == phone || o.HolderId == holderId))
                .Where(Order.CountsTowardLimit())
                .SelectMany(o => o.OrderSeats)
                .CountAsync(cancellationToken);

            if (alreadyPurchased + requested.Count > eventExists.MaxTicketsPerBuyer)
            {
                await tx.RollbackAsync(cancellationToken);
                return Result<OrderCreationResult>.Fail(ErrorType.Conflict, "too many tickets requested");
            }

            var seats = await db.EventSeats
                .Where(s => requested.Contains(s.Id))
                .Include(s => s.Seat).ThenInclude(s => s.Section)
                .ToListAsync(cancellationToken);

            var sectionPrices = await db.EventSectionPrices.Where(p => p.EventId == eventId && seats.Select(s => s.Seat.SectionId).Contains(p.SectionId)).ToDictionaryAsync(p => p.SectionId, cancellationToken: cancellationToken);

            var missingPrice = seats.Where(s => !sectionPrices.ContainsKey(s.Seat.SectionId)).Select(s => s.Id).ToList();

            if (seats.Count != requested.Count || missingPrice.Count > 0)
            {
                // Configuration error, not the client's fault: rollback happens via await using, the exception becomes 500.
                throw new InvalidOperationException($"Missing seats or section price for event {eventId}. Seats without price: {string.Join(", ", missingPrice)}");
            }

            var orderSeats = seats.Select(s => new OrderSeat
            {
                EventSeatId = s.Id,
                Price = sectionPrices[s.Seat.SectionId].Price,   // price snapshot
            }).ToList();

            var order = new Order
            {
                EventId = eventId,
                Email = email,
                Phone = phone,
                HolderId = holderId,
                Status = OrderStatus.Pending,
                OrderSeats = orderSeats,
                TotalPrice = orderSeats.Sum(os => os.Price),
            };

            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);   // CreatedAt/UpdatedAt are filled by the DbContext
            await tx.CommitAsync(cancellationToken);         // releases the app locks

            return Result<OrderCreationResult>.Ok(new OrderCreationResult(
                order.Id,
                order.Status,
                order.Email,
                order.Phone,
                order.CreatedAt,
                order.TotalPrice,
                seats.Select(s => new SeatsResult(
                    (int)s.Id,
                    s.Seat.Section.Name,
                    s.Seat.Row,
                    s.Seat.Number,
                    sectionPrices[s.Seat.SectionId].Price)).ToList()
            ));
        }

        private async Task AcquireLockAsync(string resource, int lockTimeout, CancellationToken ct)
        {
            // Runs inside the current EF transaction automatically
            var result = await db.Database.SqlQuery<int>($"""
                    DECLARE @r int;
                    EXEC @r = sp_getapplock
                         @Resource    = {resource},
                         @LockMode    = 'Exclusive',
                         @LockOwner   = 'Transaction',   -- released on commit/rollback
                         @LockTimeout = {lockTimeout};            -- ms
                    SELECT @r AS [Value];
                    """).ToListAsync(ct);

            // 0 = granted, 1 = granted after waiting, negative = timeout / deadlock / error
            if (result[0] < 0)
                throw new TimeoutException($"Could not acquire lock '{resource}' (code {result[0]})");
        }
    }
}
