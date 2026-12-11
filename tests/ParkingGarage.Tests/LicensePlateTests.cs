using ParkingGarage.Api.Domain;

namespace ParkingGarage.Tests;

public class LicensePlateTests
{
    [Theory]
    // Germany
    [InlineData("M-AB 123", "M AB 123")]
    [InlineData("m ab 123", "M AB 123")]
    [InlineData("M-AB123", "M AB 123")]
    [InlineData("  M - AB  123 ", "M AB 123")]
    [InlineData("M.AB 123", "M AB 123")]
    [InlineData("M\u2013AB 123", "M AB 123")]          // en dash
    [InlineData("M\u200B-AB 123", "M AB 123")]    // invisible zero-width space
    [InlineData("MA-B 123", "MA B 123")]
    [InlineData("mü-x 1", "MÜ X 1")]
    [InlineData("mu\u0308-x 1", "MÜ X 1")]        // Ü as U + combining sign
    [InlineData("M-AB 123E", "M AB 123 E")]       // electric
    // Austria
    [InlineData("W 12345 A", "W 12345 A")]
    [InlineData("W/81BGA", "W 81 BGA")]
    // Switzerland
    [InlineData("ZH·272577", "ZH 272577")]
    [InlineData("ZH 1234567", "ZH 1234567")]      // Zurich 7 digits
    // Croatia
    [InlineData("ČK 123-AB", "ČK 123 AB")]
    [InlineData("ši 123 ab", "ŠI 123 AB")]
    // Other European formats
    [InlineData("AB-12-CD", "AB 12 CD")]
    [InlineData("WA 12345", "WA 12345")]
    [InlineData("AB12CDE", "AB 12 CDE")]
    // Cyrillic and Greek lookalikes
    [InlineData("СА 1234 ВХ", "CA 1234 BX")]
    [InlineData("ΙΚΒ 1234", "IKB 1234")]
    public void Valid_plates_are_normalized(string input, string expected)
    {
        var isValid = LicensePlate.TryNormalize(input, out var normalized);

        Assert.True(isValid);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--")]
    [InlineData("M_AB 123")]
    [InlineData("AB#12")]
    [InlineData("Ж 123")]                         // Cyrillic letter not used on plates
    [InlineData("京A12345")]                       // not a European plate
    [InlineData("ABCDEF 12345")]                  // 11 letters/digits
    [InlineData("straße")]                        // ß has no uppercase form
    [InlineData("AB\uD800 12")]                   // broken character
    [InlineData("A\uFFFE1")]                      // invalid Unicode (Normalize throws)
    public void Invalid_plates_are_rejected(string? input)
    {
        var isValid = LicensePlate.TryNormalize(input, out _);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("M-AB 123", "MA-B 123")]          // Munich vs Mannheim
    [InlineData("FÜ S1234", "FÜS 1234")]          // Fürth vs Füssen
    [InlineData("M-AB 123", "MAB 123")]           // missing gap: taken as written, not guessed
    public void Plates_with_different_groups_stay_different(string first, string second)
    {
        LicensePlate.TryNormalize(first, out var a);
        LicensePlate.TryNormalize(second, out var b);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Cyrillic_and_latin_spelling_is_the_same_plate()
    {
        LicensePlate.TryNormalize("СА 1234 ВХ", out var cyrillic);
        LicensePlate.TryNormalize("CA 1234 BX", out var latin);

        Assert.Equal(latin, cyrillic);
    }
}
