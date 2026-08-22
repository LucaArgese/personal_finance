using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PersonalFinance.Domain.Cashflow;

public static class DuplicateFingerprint
{
    public const int CurrentVersion = 1;

    public static string Create(
        Guid accountId,
        DateOnly effectiveDate,
        Money amount,
        Currency currency,
        string? counterparty,
        string? bankReference)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainRuleException("Account ID is required for a duplicate fingerprint.");
        }

        var components = new[]
        {
            CurrentVersion.ToString(CultureInfo.InvariantCulture),
            accountId.ToString("N"),
            effectiveDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            amount.Amount.ToString("0.0000", CultureInfo.InvariantCulture),
            currency.ToString().ToUpperInvariant(),
            normalize(counterparty),
            normalize(bankReference)
        };

        var canonical = string.Concat(components.Select(component => $"{component.Length}:{component}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static string normalize(string? value) =>
        string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
