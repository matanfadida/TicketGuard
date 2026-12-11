namespace TicketGuard.Domain.Orders;

public enum OrderStatus
{
    /// <summary>Seats are held and the order is waiting for payment.</summary>
    Pending,
    Paid,
    Failed,
    /// <summary>Time ran out before payment.</summary>
    Expired,
    Cancelled
}
