using Microsoft.EntityFrameworkCore;
using Raffle.Api.Data;
using Raffle.Api.Domain;

namespace Raffle.Api.Endpoints;

public static class AttendeeEndpoints
{
    public static void Map(WebApplication app)
    {
        // Public: current entrant count (attendees still in the drum).
        app.MapGet("/api/count", async (RaffleDbContext db) =>
        {
            var count = await db.Attendees.CountAsync(a => a.Status == AttendeeStatus.Active);
            return Results.Ok(new { count });
        });
    }
}
