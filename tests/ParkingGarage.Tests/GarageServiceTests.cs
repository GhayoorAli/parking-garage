using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ParkingGarage.Api;
using ParkingGarage.Api.Services;

namespace ParkingGarage.Tests;

[Collection("Postgres")]
public class GarageServiceTests : IDisposable{
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

    private readonly TestDb _db;
    private readonly FakeTimeProvider _time = new(Start);

    public GarageServiceTests(PostgresFixture postgres)
    {
        _db = new TestDb(postgres.ConnectionString);
    }

    private GarageService CreateService(int capacity = 50) =>
        new(_db.Context, Options.Create(new GarageOptions { Capacity = capacity }), _time);

    [Fact]
    public async Task Car_can_enter_when_space_is_free()
    {
        var service = CreateService();

        var outcome = await service.EnterAsync("M AB 123");

        Assert.Equal(EntryResult.Entered, outcome.Result);
        Assert.NotNull(outcome.Session);
        Assert.Equal("M AB 123", outcome.Session.Plate);
        Assert.Equal(Start, outcome.Session.EnteredAt);
    }

    [Fact]
    public async Task Car_cannot_enter_when_garage_is_full()
    {
        var service = CreateService(capacity: 1);
        await service.EnterAsync("M AB 123");

        var outcome = await service.EnterAsync("B XY 999");

        Assert.Equal(EntryResult.GarageFull, outcome.Result);
    }

    [Fact]
    public async Task Car_cannot_enter_when_same_plate_is_inside()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");

        var outcome = await service.EnterAsync("M AB 123");

        Assert.Equal(EntryResult.AlreadyInside, outcome.Result);
    }

    [Fact]
    public async Task Entry_time_is_recorded_in_whole_seconds()
    {
        var service = CreateService();
        _time.Advance(TimeSpan.FromMilliseconds(500));

        var outcome = await service.EnterAsync("M AB 123");

        Assert.Equal(Start, outcome.Session!.EnteredAt);
    }

    public void Dispose() => _db.Dispose();
}