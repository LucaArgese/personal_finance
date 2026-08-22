using System.Diagnostics.CodeAnalysis;

namespace PersonalFinance.Domain.Cashflow;

public sealed class FamilyMember
{
    private FamilyMember(Guid id, string displayName)
    {
        Id = id;
        DisplayName = normalizeName(displayName);
    }

    private FamilyMember()
    {
        DisplayName = string.Empty;
    }

    public Guid Id { get; private set; }

    public string DisplayName { get; private set; }

    public static FamilyMember Create(Guid id, string displayName)
    {
        ensureId(id);
        return new FamilyMember(id, displayName);
    }

    public void Rename(string displayName) => DisplayName = normalizeName(displayName);

    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Deletion eligibility is behavior of the member being deleted even though its current rule depends on related account state.")]
    public void EnsureCanDelete(bool ownsAccounts)
    {
        if (ownsAccounts)
        {
            throw new DomainRuleException("A family member that owns an account cannot be deleted.");
        }
    }

    private static string normalizeName(string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        var normalized = displayName.Trim();
        if (normalized.Length is < 1 or > 100)
        {
            throw new DomainRuleException("Display name must contain between 1 and 100 characters.");
        }

        return normalized;
    }

    private static void ensureId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainRuleException("Family member ID cannot be empty.");
        }
    }
}
