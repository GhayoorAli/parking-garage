using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParkingGarage.Api.Data;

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

    // Times are recorded in whole seconds; fractions are cut off.
    private DateTimeOffset NowInWholeSeconds()
    {
        var now = time.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);
    }
}
