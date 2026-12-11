using Microsoft.EntityFrameworkCore;

namespace ParkingGarage.Api.Data;

public class ParkingDbContext(DbContextOptions<ParkingDbContext> options) : DbContext(options)
{
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var session = modelBuilder.Entity<ParkingSession>();

        session.Property(s => s.Plate).IsRequired().HasMaxLength(20);
        session.Property(s => s.Fee).HasPrecision(10, 2);

        // A plate can be inside only once: unique among sessions without an exit.
        session.HasIndex(s => s.Plate)
            .IsUnique()
            .HasFilter("\"ExitedAt\" IS NULL");
    }
}
