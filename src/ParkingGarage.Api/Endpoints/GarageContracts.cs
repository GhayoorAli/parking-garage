namespace ParkingGarage.Api.Endpoints;

public record EntryRequest(string? LicensePlate);

public record EntryResponse(string LicensePlate, DateTimeOffset EnteredAt);

public record ExitRequest(string? LicensePlate);

public record ExitResponse(
    string LicensePlate,
    DateTimeOffset EnteredAt,
    DateTimeOffset ExitedAt,
    TimeSpan Duration,
    decimal Fee);

public record StatusResponse(int Capacity, int FreeSpaces, IReadOnlyList<CarInsideResponse> CarsInside);

public record CarInsideResponse(string LicensePlate, DateTimeOffset EnteredAt);
