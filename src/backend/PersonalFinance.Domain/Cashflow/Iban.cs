using System.Globalization;
using System.Text;

namespace PersonalFinance.Domain.Cashflow;

public sealed record Iban
{
    public Iban(string value)
    {
        Value = normalize(value);
        validate(Value);
    }

    public string Value { get; }

    public override string ToString() => Value;

    private static string normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return string.Concat(value.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant();
    }

    /// <summary>Validates the ISO 13616 length, character set, and MOD-97 checksum.</summary>
    private static void validate(string value)
    {
        if (value.Length is < 15 or > 34 || value.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new DomainRuleException("IBAN must contain 15 to 34 ASCII letters or digits.");
        }

        var rearranged = string.Concat(value.AsSpan(4), value.AsSpan(0, 4));
        var remainder = 0;

        foreach (var character in rearranged)
        {
            if (char.IsDigit(character))
            {
                remainder = ((remainder * 10) + (character - '0')) % 97;
                continue;
            }

            var numericValue = character - 'A' + 10;
            remainder = ((remainder * 100) + numericValue) % 97;
        }

        if (remainder != 1)
        {
            throw new DomainRuleException("IBAN checksum is invalid.");
        }
    }
}
