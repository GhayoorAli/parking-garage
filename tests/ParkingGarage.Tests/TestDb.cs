using Microsoft.EntityFrameworkCore;
using Npgsql;
using ParkingGarage.Api.Data;

namespace ParkingGarage.Tests;

/// <summary>
/// A fresh database for one test, created with the real migrations
/// and deleted again on Dispose.
/// </summary>
public sealed class TestDb : IDisposable
{
    public ParkingDbContext Context { get; }

    public TestDb(string connectionString)
    {
        var testConnectionString = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = $"test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseNpgsql(testConnectionString)
            .Options;

        Context = new ParkingDbContext(options);
        Context.Database.Migrate();
    }

    public void Dispose()
    {
        Context.Database.EnsureDeleted();
        Context.Dispose();
    }
}
