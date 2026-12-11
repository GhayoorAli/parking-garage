using ParkingGarage.Api.Domain;

namespace ParkingGarage.Tests;

public class FeeCalculatorTests
{
    [Theory]
    [InlineData("00:00:00", 0)]
    [InlineData("00:30:00", 0)]
    [InlineData("00:30:01", 2)]
    [InlineData("01:25:00", 2)]
    [InlineData("01:30:00", 2)]
    [InlineData("01:30:01", 4)]
    [InlineData("07:30:00", 14)]
    [InlineData("07:30:01", 15)]
    [InlineData("1.00:00:00", 15)]
    [InlineData("1.00:00:01", 17)]
    [InlineData("1.01:00:00", 17)]
    [InlineData("1.07:00:00", 29)]
    [InlineData("1.07:00:01", 30)]
    [InlineData("2.00:00:00", 30)]
    [InlineData("2.01:00:00", 32)]
    [InlineData("3.00:00:00", 45)]
    public void Calculates_fee_for_duration(string duration, int expectedFee)
    {
        var fee = FeeCalculator.Calculate(TimeSpan.Parse(duration));

        Assert.Equal(expectedFee, fee);
    }

    [Fact]
    public void Negative_duration_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(TimeSpan.FromSeconds(-1)));
    }
}
