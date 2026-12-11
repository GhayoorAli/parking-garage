using ParkingGarage.Api.Domain;

namespace ParkingGarage.Tests;

public class CountryCodeTests
{
    [Theory]
    [InlineData("D", "D")]
    [InlineData("f", "F")]
    [InlineData(" ch ", "CH")]
    [InlineData("FIN", "FIN")]
    public void Valid_countries_are_normalized(string input, string expected)
    {
        var isValid = CountryCode.TryNormalize(input, out var normalized);

        Assert.True(isValid);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_country_is_valid_and_empty(string? input)
    {
        var isValid = CountryCode.TryNormalize(input, out var normalized);

        Assert.True(isValid);
        Assert.Equal("", normalized);
    }

    [Theory]
    [InlineData("ABCD")]                          // 4 letters
    [InlineData("D1")]
    [InlineData("C H")]
    [InlineData("D-")]
    [InlineData("Ö")]                             // only A–Z
    [InlineData("Д")]                        // Cyrillic letter
    public void Invalid_countries_are_rejected(string input)
    {
        var isValid = CountryCode.TryNormalize(input, out _);

        Assert.False(isValid);
    }
}
