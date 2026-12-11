using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;
using ParkingGarage.Api.Data;
using ParkingGarage.Api.Domain;

namespace ParkingGarage.Api.Services;

public class GarageService(ParkingDbContext db, IOptions<GarageOptions> options, TimeProvider time)
{
    // One fixed key: there is one garage. Any number works, it only has to be the same everywhere.
    private const long GarageLockKey = 1;

    /// <summary>
    /// Records a car entering the garage. The plate must already be normalized.
    /// </summary>
    public async Task<EntryOutcome> EnterAsync(string plate)
    {
        await using var transaction = await BeginGarageTransactionAsync();

        var carsInside = db.ParkingSessions.Where(s => s.ExitedAt == null);

        if (await carsInside.AnyAsync(s => s.Plate == plate))
            return new EntryOutcome(EntryResult.AlreadyInside);

        if (await carsInside.CountAsync() >= options.Value.Capacity)
            return new EntryOutcome(EntryResult.GarageFull);

        var session = new ParkingSession { Plate = plate, EnteredAt = NowInWholeSeconds() };
        db.ParkingSessions.Add(session);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index on active plates is the last line of defence,
            // e.g. against a writer that did not take the garage lock.
            db.Entry(session).State = EntityState.Detached;
            return new EntryOutcome(EntryResult.AlreadyInside);
        }

        await transaction.CommitAsync();

        return new EntryOutcome(EntryResult.Entered, session);
    }

    /// <summary>
    /// Records a car leaving the garage and calculates its fee.
    /// The plate must already be normalized.
    /// </summary>
    public async Task<ExitOutcome> ExitAsync(string plate)
    {
        await using var transaction = await BeginGarageTransactionAsync();

        var session = await db.ParkingSessions
            .SingleOrDefaultAsync(s => s.Plate == plate && s.ExitedAt == null);

        if (session is null)
            return new ExitOutcome(ExitResult.NotInside);

        var exitedAt = NowInWholeSeconds();
        session.ExitedAt = exitedAt;
        session.Fee = FeeCalculator.Calculate(exitedAt - session.EnteredAt);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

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

    // Entry and exit run one at a time: the transaction takes one advisory lock
    // for the whole garage, so the checks and the save can't interleave with
    // another request. The lock is transaction-level, so Postgres releases it
    // when the transaction ends (commit, rollback or a dropped connection).
    private async Task<IDbContextTransaction> BeginGarageTransactionAsync()
    {
        var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({GarageLockKey})");
        return transaction;
    }

    // Times are recorded in whole seconds; fractions are cut off.
    private DateTimeOffset NowInWholeSeconds()
    {
        var now = time.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);
    }
}
