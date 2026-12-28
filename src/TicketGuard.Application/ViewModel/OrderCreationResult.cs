using System;
using System.Collections.Generic;
using System.Text;
using TicketGuard.Application.Seats;
using TicketGuard.Domain.Orders;

namespace TicketGuard.Application.ViewModel
{
    public record OrderCreationResult(int OrderId, OrderStatus Status, string Email, string Phone, DateTimeOffset CreatedAt, decimal TotalPrice, List<SeatsResult> Seats);
}
