namespace ParkingGarage.Api.Domain;

public static class FeeCalculator
{
    private const int FreeMinutes = 30;
    private const decimal HourlyRate = 2m;
    private const decimal DailyCap = 15m;


    /// <summary>
    /// Calculates the parking fee for one stay.
    /// The first 30 minutes are free, then €2 per started hour,
    /// at most €15 per 24 hours. 
    /// </summary>
    public static decimal Calculate(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration cannot be negative.");

        var freePeriod = TimeSpan.FromMinutes(FreeMinutes);
        if (duration <= freePeriod)
            return 0m;

        var fullBlocks = duration.Ticks / TimeSpan.TicksPerDay;
        var remainder = TimeSpan.FromTicks(duration.Ticks % TimeSpan.TicksPerDay);

        // The free period applies only once, at the start of the first block.
        var chargeable = fullBlocks == 0 ? remainder - freePeriod : remainder;
        var startedHours = Math.Ceiling((decimal)chargeable.Ticks / TimeSpan.TicksPerHour);
        var remainderFee = Math.Min(DailyCap, startedHours * HourlyRate);

        return fullBlocks * DailyCap + remainderFee;
    }
}
