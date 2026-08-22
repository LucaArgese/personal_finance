using System.Diagnostics.CodeAnalysis;

namespace PersonalFinance.Domain.Cashflow;

public sealed class BankAccount
{
    private readonly HashSet<Guid> ownerIds = [];

    private BankAccount(Guid id, BankProvider bank, Iban iban, Currency balanceCurrency, IEnumerable<Guid> owners)
    {
        if (id == Guid.Empty)
        {
            throw new DomainRuleException("Bank account ID cannot be empty.");
        }

        ensureSupported(bank);

        Id = id;
        Bank = bank;
        Iban = iban;
        BalanceCurrency = balanceCurrency;

        foreach (var ownerId in owners)
        {
            addOwner(ownerId);
        }

        ensureHasOwner();
    }

    private BankAccount()
    {
        Iban = null!;
    }

    public Guid Id { get; private set; }

    public BankProvider Bank { get; private set; }

    public Iban Iban { get; private set; }

    public Currency BalanceCurrency { get; private set; }

    public IReadOnlySet<Guid> OwnerIds => ownerIds;

    public static BankAccount Create(Guid id, BankProvider bank, Iban iban, Currency balanceCurrency, IEnumerable<Guid> ownerIds)
    {
        ArgumentNullException.ThrowIfNull(iban);
        ArgumentNullException.ThrowIfNull(ownerIds);
        return new BankAccount(id, bank, iban, balanceCurrency, ownerIds);
    }

    public void AddOwner(Guid ownerId) => addOwner(ownerId);

    public void RemoveOwner(Guid ownerId)
    {
        if (!ownerIds.Contains(ownerId))
        {
            throw new DomainRuleException("The family member does not own this account.");
        }

        if (ownerIds.Count == 1)
        {
            throw new DomainRuleException("A bank account must have at least one owner.");
        }

        ownerIds.Remove(ownerId);
    }

    public void ChangeIdentity(BankProvider bank, Iban iban)
    {
        ArgumentNullException.ThrowIfNull(iban);
        ensureSupported(bank);
        Bank = bank;
        Iban = iban;
    }

    public void ChangeBalanceCurrency(Currency currency, bool hasTransactions)
    {
        if (hasTransactions && currency != BalanceCurrency)
        {
            throw new DomainRuleException("Balance currency cannot change after transactions exist.");
        }

        BalanceCurrency = currency;
    }

    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Deletion eligibility is behavior of the account being deleted even though its current rule depends on persisted financial history.")]
    public void EnsureCanDelete(bool hasTransactions, bool hasImportHistory)
    {
        if (hasTransactions || hasImportHistory)
        {
            throw new DomainRuleException("An account with transactions or import history cannot be deleted.");
        }
    }

    private void addOwner(Guid ownerId)
    {
        if (ownerId == Guid.Empty)
        {
            throw new DomainRuleException("Account owner ID cannot be empty.");
        }

        if (!ownerIds.Add(ownerId))
        {
            throw new DomainRuleException("A family member cannot own the same account twice.");
        }
    }

    private void ensureHasOwner()
    {
        if (ownerIds.Count == 0)
        {
            throw new DomainRuleException("A bank account must have at least one owner.");
        }
    }

    private static void ensureSupported(BankProvider bank)
    {
        if (!Enum.IsDefined(bank))
        {
            throw new DomainRuleException("The bank provider is not supported.");
        }
    }
}
