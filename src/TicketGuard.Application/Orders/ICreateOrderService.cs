using System;
using System.Collections.Generic;
using System.Text;
using TicketGuard.Application.ViewModel;

namespace TicketGuard.Application.Orders
{
    public interface ICreateOrderService
    {
        public Task<Result<OrderCreationResult>> CreateOrderAsync(int eventId, string email, string phone, List<long> eventSeatIds, Guid holderId, CancellationToken cancellationToken = default);
    }
}
