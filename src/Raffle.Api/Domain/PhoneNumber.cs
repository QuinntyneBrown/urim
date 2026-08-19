using System.Text;

namespace Raffle.Api.Domain;

public static class PhoneNumber
{
    public const int MinDigits = 7;
    public const int MaxDigits = 15;

    /// <summary>
    /// Reduces a phone number to digits with an optional leading '+'.
    /// Returns null when the input contains other characters or the digit
    /// count falls outside 7..15 (L2-003).
    /// </summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input.Trim();
        var sb = new StringBuilder(trimmed.Length);
        var digits = 0;
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsAsciiDigit(c)) { sb.Append(c); digits++; }
            else if (c == '+' && sb.Length == 0) sb.Append(c);
            else if (c is ' ' or '-' or '(' or ')' or '.') continue;
            else return null;
        }
        if (digits < MinDigits || digits > MaxDigits) return null;
        return sb.ToString();
    }
}
