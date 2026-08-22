using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed class BankAccountService(
    IBankAccountRepository accounts,
    IFamilyMemberRepository members,
    IIdentifierGenerator identifiers,
    IUnitOfWork unitOfWork)
{
    public async Task<BankAccount> CreateAsync(BankProvider bank, string iban, Currency currency, IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ownerIds);
        await ensureOwnersExist(ownerIds, cancellationToken);
        var normalizedIban = new Iban(iban);
        if (await accounts.ExistsAsync(bank, normalizedIban, null, cancellationToken))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "An account already exists for this bank and IBAN.");
        }

        var account = BankAccount.Create(identifiers.NewId(), bank, normalizedIban, currency, ownerIds);
        await accounts.AddAsync(account, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task<BankAccount> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await accounts.GetAsync(id, cancellationToken) ?? throw notFound(id);

    public Task<IReadOnlyList<BankAccount>> ListAsync(CancellationToken cancellationToken) => accounts.ListAsync(cancellationToken);

    public async Task<BankAccount> UpdateAsync(
        Guid id,
        BankProvider bank,
        string iban,
        Currency currency,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ownerIds);
        var account = await GetAsync(id, cancellationToken);
        await ensureOwnersExist(ownerIds, cancellationToken);
        var normalizedIban = new Iban(iban);
        if (await accounts.ExistsAsync(bank, normalizedIban, id, cancellationToken))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "An account already exists for this bank and IBAN.");
        }

        // Add replacements first so swapping the sole owner never crosses the aggregate's at-least-one-owner invariant.
        foreach (var ownerId in ownerIds.Except(account.OwnerIds))
        {
            account.AddOwner(ownerId);
        }

        foreach (var existingOwner in account.OwnerIds.Except(ownerIds).ToArray())
        {
            account.RemoveOwner(existingOwner);
        }

        if (!account.OwnerIds.SetEquals(ownerIds))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "A bank account must have the requested owners.");
        }

        account.ChangeIdentity(bank, normalizedIban);
        account.ChangeBalanceCurrency(currency, await accounts.HasTransactionsAsync(id, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await GetAsync(id, cancellationToken);
        account.EnsureCanDelete(
            await accounts.HasTransactionsAsync(id, cancellationToken),
            await accounts.HasImportHistoryAsync(id, cancellationToken));
        accounts.Remove(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ensureOwnersExist(IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken)
    {
        if (ownerIds.Count == 0 || ownerIds.Distinct().Count() != ownerIds.Count)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "At least one unique account owner is required.");
        }

        foreach (var ownerId in ownerIds)
        {
            if (await members.GetAsync(ownerId, cancellationToken) is null)
            {
                throw new ApplicationRuleException(ApplicationErrorCode.Validation, $"Account owner '{ownerId}' does not exist.");
            }
        }
    }

    private static ApplicationRuleException notFound(Guid id) =>
        new(ApplicationErrorCode.NotFound, $"Bank account '{id}' was not found.");
}
