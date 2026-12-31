using System.Linq.Expressions;
using TicketGuard.Domain.Events;
using TicketGuard.Domain.Tickets;

namespace TicketGuard.Domain.Orders;

/// <summary>
/// A purchase of one or more seats in one event, created when the buyer moves to payment.
/// Tickets are added only after a successful payment.
/// </summary>
public class Order : IAuditable
{
    public int Id { get; set; }

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    /// <summary>
    /// The registered user, or null for a guest. The User entity comes in step 5,
    /// so for now this is a plain value with no foreign key.
    /// </summary>
    public int? UserId { get; set; }

    /// <summary>Stored on every order, for guests and users alike: tickets are sent here, and the ticket limit (Z) is checked by them.</summary>
    public required string Email { get; set; }
    public required string Phone { get; set; }

    public Guid? HolderId { get; set; }

    /// <summary>Snapshot at order time: does not change if section prices change later.</summary>
    public decimal TotalPrice { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<Ticket> Tickets { get; set; } = [];

    public List<OrderSeat> OrderSeats { get; set; } = [];


    public static Expression<Func<Order, bool>> IsPendingOrProcessing() =>
        o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing;

    public static Expression<Func<Order, bool>> CountsTowardLimit() =>
    o => o.Status == OrderStatus.Paid
      || o.Status == OrderStatus.Pending
      || o.Status == OrderStatus.Processing;
}
