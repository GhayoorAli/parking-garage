using ParkingGarage.Api.Data;

namespace ParkingGarage.Api.Services;

public enum EntryResult
{
    Entered,
    GarageFull,
    AlreadyInside,
}

public record EntryOutcome(EntryResult Result, ParkingSession? Session = null);
