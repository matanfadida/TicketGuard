-- Demo data for local development: one venue, two sections, 20 seats,
-- and one published event that is on sale right now (sale opened yesterday, show in 30 days).
-- Run on the local Docker database (localhost,14330), database TicketGuard.
-- Safe to run more than once: each run adds a new venue and event, and prints the new event ID.

SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @now DATETIMEOFFSET = SYSDATETIMEOFFSET();

INSERT INTO Venues (Name, City, Address, StagePosition)
VALUES (N'Demo Arena', N'Tel Aviv', N'1 Demo St', N'Top');
DECLARE @venueId INT = SCOPE_IDENTITY();

INSERT INTO Sections (VenueId, Name) VALUES (@venueId, N'VIP');
DECLARE @vipId INT = SCOPE_IDENTITY();
INSERT INTO Sections (VenueId, Name) VALUES (@venueId, N'Balcony');
DECLARE @balconyId INT = SCOPE_IDENTITY();

-- 10 VIP seats (rows A and B) and 10 Balcony seats (rows C and D), 5 seats per row
DECLARE @n INT = 1;
WHILE @n <= 5
BEGIN
    INSERT INTO Seats (SectionId, Row, Number, MapX, MapY) VALUES
        (@vipId,     N'A', @n, @n, 1),
        (@vipId,     N'B', @n, @n, 2),
        (@balconyId, N'C', @n, @n, 3),
        (@balconyId, N'D', @n, @n, 4);
    SET @n += 1;
END;

INSERT INTO Events (Name, Artist, Description, VenueId, StartsAt, SaleStartsAt, WaitingRoomOpensAt, Status,
                    MaxActiveBuyers, SelectionMinutesWithQueue, SelectionMinutesWithoutQueue,
                    PaymentExtensionMinutes, MaxTicketsPerBuyer, CreatedAt, UpdatedAt)
VALUES (N'Demo Show', N'Demo Artist', N'Event for the MCP demo', @venueId,
        DATEADD(DAY, 30, @now), DATEADD(DAY, -1, @now), DATEADD(DAY, -1, @now), N'Published',
        1000, 10, 15, 5, 4, @now, @now);
DECLARE @eventId INT = SCOPE_IDENTITY();

INSERT INTO EventSectionPrices (EventId, SectionId, Price) VALUES
    (@eventId, @vipId, 250.00),
    (@eventId, @balconyId, 120.00);

-- Every seat in the venue starts as Available for this event
INSERT INTO EventSeats (EventId, SeatId, Status)
SELECT @eventId, s.Id, N'Available'
FROM Seats s
JOIN Sections sec ON sec.Id = s.SectionId
WHERE sec.VenueId = @venueId;

COMMIT;

SELECT @eventId AS NewEventId;
