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
    private readonly DbContextOptions<ParkingDbContext> _options;

    public ParkingDbContext Context { get; }

    public TestDb(string connectionString)
    {
        var testConnectionString = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = $"test_{Guid.NewGuid():N}",
        }.ConnectionString;

        _options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseNpgsql(testConnectionString)
            .Options;

        Context = new ParkingDbContext(_options);
        Context.Database.Migrate();
    }

    /// <summary>
    /// A new context on the same test database, to simulate another request.
    /// The caller disposes it.
    /// </summary>
    public ParkingDbContext CreateContext() => new(_options);

    public void Dispose()
    {
        Context.Database.EnsureDeleted();
        Context.Dispose();
    }
}
