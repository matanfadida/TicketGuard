using System;
using System.Collections.Generic;
using System.Text;

namespace TicketGuard.Mcp.Model
{
    public record AvailableSeat(int SeatId, string SectionName, string Row, int Number, decimal Price);
}
