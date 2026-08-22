using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class BankAccountRepository(CashflowDbContext context) : IBankAccountRepository
{
    public async Task AddAsync(BankAccount account, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(account);
        await context.BankAccounts.AddAsync(account, cancellationToken);
        foreach (var ownerId in account.OwnerIds) await context.BankAccountOwners.AddAsync(new BankAccountOwnerRecord { AccountId = account.Id, MemberId = ownerId }, cancellationToken);
    }

    public async Task<BankAccount?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await context.BankAccounts.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (account is not null) await hydrateOwners(account, cancellationToken);
        return account;
    }

    public async Task<IReadOnlyList<BankAccount>> ListAsync(CancellationToken cancellationToken)
    {
        var accounts = await context.BankAccounts.OrderBy(item => item.Bank).ThenBy(item => item.Iban).ThenBy(item => item.Id).ToListAsync(cancellationToken);
        foreach (var account in accounts) await hydrateOwners(account, cancellationToken);
        return accounts;
    }

    public Task<bool> ExistsAsync(BankProvider bank, Iban iban, Guid? excludingId, CancellationToken cancellationToken) => context.BankAccounts.AnyAsync(item => item.Bank == bank && item.Iban == iban && item.Id != excludingId, cancellationToken);
    public Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => context.Transactions.AnyAsync(item => item.AccountId == id, cancellationToken);
    public Task<bool> HasImportHistoryAsync(Guid id, CancellationToken cancellationToken) => context.ImportBatches.AnyAsync(item => item.AccountId == id, cancellationToken);
    public void Remove(BankAccount account) => context.BankAccounts.Remove(account);

    internal async Task SynchronizeOwnersAsync(CancellationToken cancellationToken)
    {
        foreach (var account in context.ChangeTracker.Entries<BankAccount>().Where(entry => entry.State is not EntityState.Added and not EntityState.Deleted).Select(entry => entry.Entity).ToArray())
        {
            var existing = await context.BankAccountOwners.Where(owner => owner.AccountId == account.Id).ToListAsync(cancellationToken);
            context.BankAccountOwners.RemoveRange(existing.Where(owner => !account.OwnerIds.Contains(owner.MemberId)));
            foreach (var ownerId in account.OwnerIds.Except(existing.Select(owner => owner.MemberId))) context.BankAccountOwners.Add(new BankAccountOwnerRecord { AccountId = account.Id, MemberId = ownerId });
        }
    }

    private async Task hydrateOwners(BankAccount account, CancellationToken cancellationToken)
    {
        if (account.OwnerIds.Count > 0) return;
        var ownerIds = await context.BankAccountOwners.Where(owner => owner.AccountId == account.Id).Select(owner => owner.MemberId).ToListAsync(cancellationToken);
        foreach (var ownerId in ownerIds) account.AddOwner(ownerId);
    }
}
