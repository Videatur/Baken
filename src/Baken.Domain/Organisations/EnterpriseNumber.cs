using System.Globalization;
using Baken.Domain.Common;

namespace Baken.Domain.Organisations;

/// <summary>
/// Belgian enterprise number (KBO/BCE), for example 0403.170.701.
/// Ten digits starting with 0 or 1; the last two are 97 minus the first eight modulo 97.
/// </summary>
public static class EnterpriseNumber
{
    private const int Length = 10;

    /// <summary>Accepts the usual ways of writing the number and returns it as 0123.456.789.</summary>
    public static string Parse(string? value)
    {
        var digits = StripFormatting(value);
        if (!HasValidShape(digits) || !HasValidCheckDigits(digits))
        {
            throw new DomainException("Enter a valid Belgian enterprise number, for example 0403.170.701.");
        }

        return $"{digits[..4]}.{digits[4..7]}.{digits[7..]}";
    }

    private static string StripFormatting(string? value)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.StartsWith("BE", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        return text.Replace(".", string.Empty).Replace(" ", string.Empty);
    }

    private static bool HasValidShape(string digits) =>
        digits.Length == Length && digits.All(char.IsAsciiDigit) && digits[0] is '0' or '1';

    private static bool HasValidCheckDigits(string digits) =>
        97 - ParseDigits(digits[..8]) % 97 == ParseDigits(digits[8..]);

    private static int ParseDigits(string digits) => int.Parse(digits, CultureInfo.InvariantCulture);
}
