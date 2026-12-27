using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketGuard.Application.Seats;
using TicketGuard.Infrastructure.Persistence;
using TicketGuard.IntegrationTests.Fixtures;

namespace TicketGuard.IntegrationTests.Seats;

public class AvailableSeatsTests(SqlServerFixture fixture) : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task GetAvailable_WhenSeatIsFree_ReturnsIt()
    {
        var (eventId, seatId) = await fixture.CreateEventWithOneSeatAsync();

        var seats = await GetAvailableAsync(eventId);

        Assert.Contains(seats, s => s.SeatId == seatId);
    }

    [Fact]
    public async Task GetAvailable_WhenSeatIsHeld_DoesNotReturnIt()
    {
        var (eventId, seatId) = await fixture.CreateEventWithOneSeatAsync();
        await HoldAsync(eventId, seatId);

        var seats = await GetAvailableAsync(eventId);

        Assert.DoesNotContain(seats, s => s.SeatId == seatId);
    }

    [Fact]
    public async Task GetAvailable_WhenHoldExpiredButNotReleasedYet_ReturnsIt()
    {
        // The background cleanup runs rarely, so the row still says Held.
        // The list must still show the seat, because a hold on it would succeed.
        var (eventId, seatId) = await fixture.CreateEventWithOneSeatAsync();
        await HoldAsync(eventId, seatId);
        await ExpireHoldAsync(eventId, seatId);

        var seats = await GetAvailableAsync(eventId);

        Assert.Contains(seats, s => s.SeatId == seatId);
    }

    [Fact]
    public async Task GetAvailable_WhenEventDoesNotExist_ReturnsNotFound()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/events/999999/seats?status=available");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?status=sold")]
    public async Task GetAvailable_WhenStatusMissingOrUnsupported_ReturnsBadRequest(string query)
    {
        var (eventId, _) = await fixture.CreateEventWithOneSeatAsync();

        var response = await fixture.Factory.CreateClient().GetAsync($"/events/{eventId}/seats{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ----- helpers -----

    private async Task<List<SeatsResult>> GetAvailableAsync(int eventId)
    {
        var response = await fixture.Factory.CreateClient().GetAsync($"/events/{eventId}/seats?status=available");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<SeatsResult>>())!;
    }

    private async Task HoldAsync(int eventId, int seatId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/events/{eventId}/seats/{seatId}/hold");
        request.Headers.Add("X-Holder-Id", Guid.NewGuid().ToString());
        var response = await fixture.Factory.CreateClient().SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task ExpireHoldAsync(int eventId, int seatId)
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TicketGuardDbContext>();
        await db.EventSeats
            .Where(s => s.EventId == eventId && s.SeatId == seatId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.HeldUntil, DateTimeOffset.UtcNow.AddMinutes(-1)));
    }
}
