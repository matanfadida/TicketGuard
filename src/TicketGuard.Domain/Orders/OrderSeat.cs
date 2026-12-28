using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using TicketGuard.Domain.Events;
using TicketGuard.Domain.Venues;

namespace TicketGuard.Domain.Orders
{
    public class OrderSeat
    {
        public long Id { get; set; }

        public decimal Price { get; set; }

        public long EventSeatId { get; set; }

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;

        public EventSeat EventSeat { get; set; } = null!;

    }
}
