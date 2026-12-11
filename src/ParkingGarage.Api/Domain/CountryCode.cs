namespace ParkingGarage.Api.Domain;

public static class CountryCode
{
    private const int MaxLetters = 3;

    /// <summary>
    /// Normalizes the country letters from a plate's blue strip (D, F, I, CH, ...).
    /// The country is optional: missing input is valid and gives an empty string.
    /// Example: " ch " → "CH".
    /// </summary>
    /// <returns>True with the normalized country if valid; otherwise false.</returns>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return true;

        var country = input.Trim();
        if (country.Length > MaxLetters || !country.All(char.IsAsciiLetter))
            return false;

        normalized = country.ToUpperInvariant();
        return true;
    }
}
