using ParkingGarage.Api.Data;

namespace ParkingGarage.Api.Services;

public enum EntryResult
{
    Entered,
    GarageFull,
    AlreadyInside,
}

public record EntryOutcome(EntryResult Result, ParkingSession? Session = null);

public enum ExitResult
{
    Exited,
    NotInside,
}

public record ExitOutcome(ExitResult Result, ParkingSession? Session = null);

public record GarageStatus(int Capacity, int FreeSpaces, IReadOnlyList<ParkingSession> CarsInside);
