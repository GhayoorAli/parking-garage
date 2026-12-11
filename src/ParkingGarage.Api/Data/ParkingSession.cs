namespace ParkingGarage.Api.Data;

public class ParkingSession
{
    public int Id { get; set; }
    public string Plate { get; set; } = string.Empty;
    public DateTimeOffset EnteredAt { get; set; }
    public DateTimeOffset? ExitedAt { get; set; }
    public decimal? Fee { get; set; }
}
