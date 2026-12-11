using System.Globalization;
using System.Text;

namespace ParkingGarage.Api.Domain;

public static class LicensePlate
{
    private const int MaxCharacters = 10;

    // Bulgarian, Greek, Ukrainian and Belarusian plates only use Cyrillic/Greek
    // letters that look like Latin ones. They count as the same letter.
    private static readonly Dictionary<char, char> LookAlikes = new()
    {
        // Cyrillic
        ['А'] = 'A', ['В'] = 'B', ['Е'] = 'E', ['І'] = 'I', ['К'] = 'K', ['М'] = 'M', ['Н'] = 'H',
        ['О'] = 'O', ['Р'] = 'P', ['С'] = 'C', ['Т'] = 'T', ['У'] = 'Y', ['Х'] = 'X',
        // Greek
        ['Α'] = 'A', ['Β'] = 'B', ['Ε'] = 'E', ['Ζ'] = 'Z', ['Η'] = 'H', ['Ι'] = 'I', ['Κ'] = 'K',
        ['Μ'] = 'M', ['Ν'] = 'N', ['Ο'] = 'O', ['Ρ'] = 'P', ['Τ'] = 'T', ['Υ'] = 'Y', ['Χ'] = 'X',
    };

    /// <summary>
    /// Normalizes a license plate. The plate is taken as written: case and
    /// separator type are ignored, but gaps are part of the plate, so
    /// M-AB 123, MA-B 123 and MAB 123 are three different plates.
    /// Example: "m-ab123" → "M AB 123".
    /// </summary>
    /// <returns>True with the normalized plate if valid; otherwise false.</returns>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        // Normalize(): "Ü" may arrive as one character or as "U" + a combining sign.
        // It throws on broken characters (e.g. lone surrogates); that is an invalid plate.
        string text;
        try
        {
            text = input.Normalize();
        }
        catch (ArgumentException)
        {
            return false;
        }

        var result = new StringBuilder();
        var count = 0;
        char? previous = null; // null right after a separator

        foreach (var raw in text)
        {
            // Invisible characters (e.g. zero-width space from copied text) are ignored.
            if (char.GetUnicodeCategory(raw) == UnicodeCategory.Format)
                continue;

            if (IsSeparator(raw))
            {
                previous = null;
                continue;
            }

            var c = char.ToUpperInvariant(raw);
            c = LookAlikes.GetValueOrDefault(c, c);
            if (!IsLatinLetter(c) && !char.IsAsciiDigit(c))
                return false;

            // New group after a separator, or where letters switch to digits (or back).
            var startsNewGroup = result.Length > 0
                && (previous is null || char.IsAsciiDigit(previous.Value) != char.IsAsciiDigit(c));
            if (startsNewGroup)
                result.Append(' ');

            result.Append(c);
            previous = c;

            if (++count > MaxCharacters)
                return false;
        }

        if (count == 0)
            return false;

        normalized = result.ToString();
        return true;
    }

    // Spaces, any dash, dots, the Swiss middle dot (ZH·123456) and slashes.
    private static bool IsSeparator(char c) =>
        char.IsWhiteSpace(c)
        || char.GetUnicodeCategory(c) == UnicodeCategory.DashPunctuation
        || c is '.' or '·' or '/';

    // Uppercase Latin letters, including accented ones (Ä, Ö, Ü, Č, Š, Ž, ...).
    // Letters without an uppercase form (ß, ª, º) never appear on plates.
    // U+024F is the end of the Latin Extended-B block.
    private static bool IsLatinLetter(char c) => c <= '\u024F' && char.IsUpper(c);
}
