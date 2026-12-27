namespace TicketGuard.Application.Seats;

/// <summary>One available seat, as returned to clients (and to the MCP tool).</summary>
public record SeatsResult(int SeatId, string SectionName, string Row, int Number, decimal Price);
