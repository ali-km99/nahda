using System.Text;

namespace Nahda.Domain.ValueObjects;

/// <summary>
/// A normalized Libyan mobile number in E.164 form (+218 followed by nine digits).
/// Accepts common international and national dialing forms and Arabic-Indic digits.
/// </summary>
public readonly record struct LibyanMobileNumber
{
    public string E164 { get; }

    private LibyanMobileNumber(string e164) => E164 = e164;

    public static LibyanMobileNumber Parse(string? value)
    {
        if (!TryParse(value, out var number))
            throw new FormatException("Enter a valid Libyan mobile number.");

        return number;
    }

    public static bool TryParse(string? value, out LibyanMobileNumber number)
    {
        number = default;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 40)
            return false;

        var digits = new StringBuilder(value.Length);
        var plusSeen = false;
        var contentSeen = false;

        foreach (var character in value)
        {
            if (TryNormalizeDigit(character, out var digit))
            {
                digits.Append(digit);
                contentSeen = true;
                continue;
            }

            if (char.IsWhiteSpace(character) || character is '-' or '(' or ')' or '.')
                continue;

            if (character == '+' && !contentSeen && !plusSeen)
            {
                plusSeen = true;
                continue;
            }

            return false;
        }

        var localNumber = digits.ToString();
        if (localNumber.StartsWith("00218", StringComparison.Ordinal))
            localNumber = localNumber[5..];
        else if (localNumber.StartsWith("218", StringComparison.Ordinal))
            localNumber = localNumber[3..];
        else if (localNumber.Length == 10 && localNumber.StartsWith("09", StringComparison.Ordinal))
            localNumber = localNumber[1..];

        if (localNumber.Length != 9 || localNumber[0] != '9')
            return false;

        number = new LibyanMobileNumber($"+218{localNumber}");
        return true;
    }

    public override string ToString() => E164;

    private static bool TryNormalizeDigit(char character, out char normalized)
    {
        if (character is >= '0' and <= '9')
        {
            normalized = character;
            return true;
        }

        if (character is >= '\u0660' and <= '\u0669')
        {
            normalized = (char)('0' + character - '\u0660');
            return true;
        }

        if (character is >= '\u06F0' and <= '\u06F9')
        {
            normalized = (char)('0' + character - '\u06F0');
            return true;
        }

        normalized = default;
        return false;
    }
}
