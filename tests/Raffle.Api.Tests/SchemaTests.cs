// Acceptance Test
// Traces to: L2-002
// Description: Verify EF migrations create the Attendees/Prizes/Draws schema with the designed shapes and indexes.

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Raffle.Api.Data;
using Raffle.Api.Domain;

namespace Raffle.Api.Tests;

[Collection("api")]
public class SchemaTests(RaffleApiFactory factory)
{
    [Fact]
    public async Task Migrations_are_applied_on_startup()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RaffleDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
    }

    [Fact]
    public async Task Tables_and_unique_indexes_exist()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RaffleDbContext>();

        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT TABLE_NAME AS Value FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'")
            .ToListAsync();
        Assert.Contains("Attendees", tables);
        Assert.Contains("Prizes", tables);
        Assert.Contains("Draws", tables);

        var uniqueIndexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT i.name AS Value FROM sys.indexes i JOIN sys.tables t ON i.object_id = t.object_id " +
                "WHERE i.is_unique = 1 AND t.name IN ('Attendees','Draws') AND i.is_primary_key = 0")
            .ToListAsync();
        Assert.Contains(uniqueIndexes, name => name.Contains("PhoneNumber"));
        Assert.Contains(uniqueIndexes, name => name.Contains("PrizeId"));
    }

    [Fact]
    public async Task Attendee_and_draw_rows_store_the_designed_fields()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RaffleDbContext>();

        var attendee = new Attendee
        {
            Id = Guid.NewGuid(),
            Name = "Schema Probe",
            PhoneNumber = "+15550000001",
            Background = "Software Engineer",
            JoinedAt = DateTimeOffset.UtcNow,
            Status = AttendeeStatus.Active,
        };
        var prize = new Prize { Id = Guid.NewGuid(), Name = "Schema Prize", CreatedAt = DateTimeOffset.UtcNow };
        db.Attendees.Add(attendee);
        db.Prizes.Add(prize);
        await db.SaveChangesAsync();

        db.Draws.Add(new Draw
        {
            Id = Guid.NewGuid(),
            PrizeId = prize.Id,
            AttendeeId = attendee.Id,
            ConfirmedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var stored = await db.Attendees.AsNoTracking().SingleAsync(a => a.Id == attendee.Id);
        Assert.Equal(AttendeeStatus.Active, stored.Status);
        Assert.Equal("+15550000001", stored.PhoneNumber);

        db.Draws.RemoveRange(db.Draws.Where(d => d.PrizeId == prize.Id));
        db.Prizes.Remove(prize);
        db.Attendees.Remove(await db.Attendees.SingleAsync(a => a.Id == attendee.Id));
        await db.SaveChangesAsync();
    }
}
