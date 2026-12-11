using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParkingGarage.Api.Data;
using ParkingGarage.Api.Domain;

namespace ParkingGarage.Api.Services;

public class GarageService(ParkingDbContext db, IOptions<GarageOptions> options, TimeProvider time)
{
    /// <summary>
    /// Records a car entering the garage. The plate must already be normalized.
    /// </summary>
    public async Task<EntryOutcome> EnterAsync(string plate)
    {
        var carsInside = db.ParkingSessions.Where(s => s.ExitedAt == null);

        if (await carsInside.AnyAsync(s => s.Plate == plate))
            return new EntryOutcome(EntryResult.AlreadyInside);

        if (await carsInside.CountAsync() >= options.Value.Capacity)
            return new EntryOutcome(EntryResult.GarageFull);

        var session = new ParkingSession { Plate = plate, EnteredAt = NowInWholeSeconds() };
        db.ParkingSessions.Add(session);
        await db.SaveChangesAsync();

        return new EntryOutcome(EntryResult.Entered, session);
    }

    /// <summary>
    /// Records a car leaving the garage and calculates its fee.
    /// The plate must already be normalized.
    /// </summary>
    public async Task<ExitOutcome> ExitAsync(string plate)
    {
        var session = await db.ParkingSessions
            .SingleOrDefaultAsync(s => s.Plate == plate && s.ExitedAt == null);

        if (session is null)
            return new ExitOutcome(ExitResult.NotInside);

        var exitedAt = NowInWholeSeconds();
        session.ExitedAt = exitedAt;
        session.Fee = FeeCalculator.Calculate(exitedAt - session.EnteredAt);
        await db.SaveChangesAsync();

        return new ExitOutcome(ExitResult.Exited, session);
    }

    /// <summary>
    /// Returns the capacity, the free spaces and the cars currently inside,
    /// oldest entry first.
    /// </summary>
    public async Task<GarageStatus> GetStatusAsync()
    {
        var carsInside = await db.ParkingSessions
            .AsNoTracking()
            .Where(s => s.ExitedAt == null)
            .OrderBy(s => s.EnteredAt)
            .ThenBy(s => s.Id)
            .ToListAsync();

        var capacity = options.Value.Capacity;
        var freeSpaces = Math.Max(0, capacity - carsInside.Count);

        return new GarageStatus(capacity, freeSpaces, carsInside);
    }

    // Times are recorded in whole seconds; fractions are cut off.
    private DateTimeOffset NowInWholeSeconds()
    {
        var now = time.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);
    }
}
