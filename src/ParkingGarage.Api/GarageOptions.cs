using System.ComponentModel.DataAnnotations;

namespace ParkingGarage.Api;

public class GarageOptions
{
    public const string SectionName = "Garage";

    [Range(1, int.MaxValue)]
    public int Capacity { get; set; }
}
