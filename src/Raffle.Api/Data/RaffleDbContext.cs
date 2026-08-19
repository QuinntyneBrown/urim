using Microsoft.EntityFrameworkCore;
using Raffle.Api.Domain;

namespace Raffle.Api.Data;

public class RaffleDbContext(DbContextOptions<RaffleDbContext> options) : DbContext(options)
{
    public DbSet<Attendee> Attendees => Set<Attendee>();
    public DbSet<Prize> Prizes => Set<Prize>();
    public DbSet<Draw> Draws => Set<Draw>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Attendee>(b =>
        {
            b.Property(a => a.Name).HasMaxLength(80).IsRequired();
            b.Property(a => a.PhoneNumber).HasMaxLength(16).IsRequired();
            b.Property(a => a.Background).HasMaxLength(120).IsRequired();
            b.Property(a => a.Status).HasConversion<string>().HasMaxLength(16);
            b.HasIndex(a => a.PhoneNumber).IsUnique();   // L2-029
        });

        modelBuilder.Entity<Prize>(b =>
        {
            b.Property(p => p.Name).HasMaxLength(80).IsRequired();
            b.Property(p => p.Description).HasMaxLength(200);
        });

        modelBuilder.Entity<Draw>(b =>
        {
            b.HasIndex(d => d.PrizeId).IsUnique();       // L2-029
            b.HasOne<Prize>().WithMany().HasForeignKey(d => d.PrizeId);
            b.HasOne<Attendee>().WithMany().HasForeignKey(d => d.AttendeeId);
        });
    }
}
