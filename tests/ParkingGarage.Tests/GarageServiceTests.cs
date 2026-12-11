using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ParkingGarage.Api;
using ParkingGarage.Api.Services;

namespace ParkingGarage.Tests;

[Collection("Postgres")]
public class GarageServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

    private readonly TestDb _db;
    private readonly FakeTimeProvider _time = new(Start);

    public GarageServiceTests(PostgresFixture postgres)
    {
        _db = new TestDb(postgres.ConnectionString);
    }

    private GarageService CreateService(int capacity = 50) =>
        new(_db.Context, Options.Create(new GarageOptions { Capacity = capacity }), _time);

    // Entry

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

    // Exit

    [Fact]
    public async Task Car_cannot_leave_when_not_inside()
    {
        var service = CreateService();

        var outcome = await service.ExitAsync("M AB 123");

        Assert.Equal(ExitResult.NotInside, outcome.Result);
    }

    [Fact]
    public async Task Exit_returns_exit_time_and_fee()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");
        _time.Advance(new TimeSpan(1, 30, 1));

        var outcome = await service.ExitAsync("M AB 123");

        Assert.Equal(ExitResult.Exited, outcome.Result);
        Assert.Equal(Start + new TimeSpan(1, 30, 1), outcome.Session!.ExitedAt);
        Assert.Equal(4m, outcome.Session.Fee);
    }

    [Fact]
    public async Task Fractions_of_a_second_are_ignored_for_the_fee()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");
        _time.Advance(TimeSpan.FromMinutes(30) + TimeSpan.FromMilliseconds(900));

        var outcome = await service.ExitAsync("M AB 123");

        Assert.Equal(0m, outcome.Session!.Fee);
    }

    [Fact]
    public async Task Car_cannot_leave_twice()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");
        await service.ExitAsync("M AB 123");

        var outcome = await service.ExitAsync("M AB 123");

        Assert.Equal(ExitResult.NotInside, outcome.Result);
    }

    [Fact]
    public async Task Car_can_enter_again_after_leaving()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");
        await service.ExitAsync("M AB 123");

        var outcome = await service.EnterAsync("M AB 123");

        Assert.Equal(EntryResult.Entered, outcome.Result);
    }

    [Fact]
    public async Task Leaving_frees_a_space()
    {
        var service = CreateService(capacity: 1);
        await service.EnterAsync("M AB 123");
        await service.ExitAsync("M AB 123");

        var outcome = await service.EnterAsync("B XY 999");

        Assert.Equal(EntryResult.Entered, outcome.Result);
    }

    // Status

    [Fact]
    public async Task Empty_garage_has_all_spaces_free()
    {
        var service = CreateService(capacity: 50);

        var status = await service.GetStatusAsync();

        Assert.Equal(50, status.Capacity);
        Assert.Equal(50, status.FreeSpaces);
        Assert.Empty(status.CarsInside);
    }

    [Fact]
    public async Task Status_shows_free_spaces_and_cars_inside()
    {
        var service = CreateService(capacity: 50);
        await service.EnterAsync("M AB 123");
        await service.EnterAsync("B XY 999");
        await service.ExitAsync("B XY 999");

        var status = await service.GetStatusAsync();

        Assert.Equal(49, status.FreeSpaces);
        var car = Assert.Single(status.CarsInside);
        Assert.Equal("M AB 123", car.Plate);
        Assert.Equal(Start, car.EnteredAt);
    }

    [Fact]
    public async Task Cars_inside_are_ordered_by_entry_time()
    {
        var service = CreateService();
        await service.EnterAsync("M AB 123");
        _time.Advance(TimeSpan.FromMinutes(5));
        await service.EnterAsync("B XY 999");

        var status = await service.GetStatusAsync();

        Assert.Equal(["M AB 123", "B XY 999"], status.CarsInside.Select(c => c.Plate));
    }

    [Fact]
    public async Task Free_spaces_never_go_below_zero()
    {
        await CreateService(capacity: 2).EnterAsync("M AB 123");
        await CreateService(capacity: 2).EnterAsync("B XY 999");

        var status = await CreateService(capacity: 1).GetStatusAsync();

        Assert.Equal(0, status.FreeSpaces);
    }

        // Concurrency

    [Fact]
    public async Task Concurrent_entries_cannot_overfill_the_garage()
    {
        var entries = Enumerable.Range(1, 10)
            .Select(i => EnterWithOwnContext($"CAR {i}", capacity: 1));

        var results = await Task.WhenAll(entries);

        Assert.Equal(1, results.Count(r => r == EntryResult.Entered));
        Assert.Equal(9, results.Count(r => r == EntryResult.GarageFull));
    }

    [Fact]
    public async Task Concurrent_entries_with_same_plate_let_only_one_in()
    {
        var entries = Enumerable.Range(1, 10)
            .Select(_ => EnterWithOwnContext("M AB 123", capacity: 50));

        var results = await Task.WhenAll(entries);

        Assert.Equal(1, results.Count(r => r == EntryResult.Entered));
        Assert.Equal(9, results.Count(r => r == EntryResult.AlreadyInside));
    }

    // Each simulated request gets its own DbContext, like real HTTP requests.
    private async Task<EntryResult> EnterWithOwnContext(string plate, int capacity)
    {
        await using var context = _db.CreateContext();
        var service = new GarageService(
            context, Options.Create(new GarageOptions { Capacity = capacity }), _time);

        var outcome = await service.EnterAsync(plate);
        return outcome.Result;
    }

    public void Dispose() => _db.Dispose();
}