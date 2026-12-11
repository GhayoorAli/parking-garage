using Testcontainers.PostgreSql;

namespace ParkingGarage.Tests;

/// <summary>
/// Starts one PostgreSQL container for the whole test run.
/// Docker must be running.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

// Test classes marked [Collection("Postgres")] share the one container.
[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>;
