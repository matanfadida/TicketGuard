using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TicketGuard.Mcp.Model;

namespace TicketGuard.Mcp.Tools
{
    [McpServerToolType]
    public class SeatTools(IHttpClientFactory httpClientFactory)
    {
        [McpServerTool, Description("Lists the seats that can be booked right now for one event, with section, row, number and price. " +
                                "If the user did not give an event ID, ask for it. Do not guess.")]
        public async Task<string> GetAvailableSeats(
        [Description("The numeric event ID")] int eventId,
        CancellationToken cancellationToken)
        {
            var client = httpClientFactory.CreateClient("TicketGuardApi");

            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync($"events/{eventId}/seats?status=available", cancellationToken);
            }
            catch (HttpRequestException)
            {
                return "The TicketGuard API is not reachable right now.";
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
                return $"Event {eventId} does not exist.";

            if (response.StatusCode == HttpStatusCode.Conflict)
                return $"Event {eventId} is not on sale right now.";

            if (!response.IsSuccessStatusCode)
                return $"Unexpected error from the API ({(int)response.StatusCode}).";

            var seats = await response.Content.ReadFromJsonAsync<List<AvailableSeat>>(cancellationToken) ?? [];

            return seats.Count == 0
                ? $"Event {eventId} is on sale, but no seats are available."
                : JsonSerializer.Serialize(seats);
        }
    }
}
