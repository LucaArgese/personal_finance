using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class TransactionRepository(CashflowDbContext context) : ITransactionRepository
{
    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        await context.Transactions.AddAsync(transaction, cancellationToken);
        await addErrors(transaction, cancellationToken);
    }

    public async Task<Transaction?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await context.Transactions.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (transaction is not null) await hydrateErrors(transaction, cancellationToken);
        return transaction;
    }

    public async Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = ApplyFilter(context.Transactions, filter);
        var total = await query.CountAsync(cancellationToken);
        query = applyOrdering(query, filter.SortBy, filter.Descending);
        var items = await query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(cancellationToken);
        foreach (var item in items) await hydrateErrors(item, cancellationToken);
        return new PagedResult<Transaction>(items, filter.Page, filter.PageSize, total);
    }

    public Task<Transaction?> FindByBankTransactionIdAsync(Guid accountId, string bankTransactionId, CancellationToken cancellationToken) =>
        context.Transactions.SingleOrDefaultAsync(item => item.AccountId == accountId && item.BankTransactionId == bankTransactionId && item.Status == TransactionStatus.Valid, cancellationToken);

    public Task<bool> FingerprintExistsAsync(Guid accountId, string fingerprint, int version, CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(item => item.AccountId == accountId && item.DuplicateFingerprint == fingerprint && item.FingerprintVersion == version, cancellationToken);

    public async Task<IReadOnlyList<Transaction>> FindTransferCandidatesAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (!transaction.EffectiveDate.HasValue || !transaction.ChargedAmount.HasValue || !transaction.ChargedCurrency.HasValue || !transaction.Direction.HasValue) return [];
        var opposite = transaction.Direction == TransactionDirection.Incoming ? TransactionDirection.Outgoing : TransactionDirection.Incoming;
        return await context.Transactions
            .Where(item => item.Id != transaction.Id && item.AccountId != transaction.AccountId && item.EffectiveDate == transaction.EffectiveDate && item.ChargedAmount == transaction.ChargedAmount && item.ChargedCurrency == transaction.ChargedCurrency && item.Direction == opposite && item.Status == TransactionStatus.Valid && item.InternalTransferId == null)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public byte[] GetConcurrencyToken(Transaction transaction) =>
        (byte[])context.Entry(transaction).Property("Version").CurrentValue!;

    public void SetExpectedConcurrencyToken(Transaction transaction, byte[] expectedToken)
    {
        ArgumentNullException.ThrowIfNull(expectedToken);
        context.Entry(transaction).Property("Version").OriginalValue = expectedToken;
    }

    internal async Task SynchronizeValidationErrorsAsync(CancellationToken cancellationToken)
    {
        foreach (var transaction in context.ChangeTracker.Entries<Transaction>().Where(entry => entry.State is not EntityState.Added and not EntityState.Deleted).Select(entry => entry.Entity).ToArray())
        {
            var existing = await context.TransactionValidationErrors.Where(error => error.TransactionId == transaction.Id).ToListAsync(cancellationToken);
            context.TransactionValidationErrors.RemoveRange(existing);
            await addErrors(transaction, cancellationToken);
        }
    }

    private async Task hydrateErrors(Transaction transaction, CancellationToken cancellationToken)
    {
        if (transaction.Status != TransactionStatus.NeedsReview || transaction.ValidationErrors.Count > 0) return;
        var errors = await context.TransactionValidationErrors.AsNoTracking().Where(error => error.TransactionId == transaction.Id).OrderBy(error => error.Sequence).Select(error => error.Message).ToListAsync(cancellationToken);
        transaction.RestoreValidationErrors(errors);
    }

    private async Task addErrors(Transaction transaction, CancellationToken cancellationToken)
    {
        for (var index = 0; index < transaction.ValidationErrors.Count; index++)
        {
            await context.TransactionValidationErrors.AddAsync(new TransactionValidationErrorRecord { TransactionId = transaction.Id, Sequence = index + 1, Message = transaction.ValidationErrors[index] }, cancellationToken);
        }
    }

    internal IQueryable<Transaction> ApplyFilter(IQueryable<Transaction> query, TransactionFilter filter)
    {
        if (filter.From.HasValue) query = query.Where(item => item.EffectiveDate >= filter.From);
        if (filter.To.HasValue) query = query.Where(item => item.EffectiveDate <= filter.To);
        if (filter.AccountId.HasValue) query = query.Where(item => item.AccountId == filter.AccountId);
        if (filter.OwnerId.HasValue) query = query.Where(item => context.BankAccountOwners.Any(owner => owner.MemberId == filter.OwnerId && owner.AccountId == item.AccountId));
        if (filter.CategoryId.HasValue) query = query.Where(item => item.CategoryId == filter.CategoryId);
        if (filter.Type.HasValue) query = query.Where(item => item.Type == filter.Type);
        if (filter.Direction.HasValue) query = query.Where(item => item.Direction == filter.Direction);
        if (filter.Currency.HasValue) query = query.Where(item => item.ChargedCurrency == filter.Currency);
        if (!string.IsNullOrWhiteSpace(filter.Counterparty)) query = query.Where(item => item.Counterparty != null && item.Counterparty.Contains(filter.Counterparty));
        return query;
    }

    private static IQueryable<Transaction> applyOrdering(IQueryable<Transaction> query, string sortBy, bool descending) => (sortBy.ToUpperInvariant(), descending) switch
    {
        ("AMOUNT", false) => query.OrderBy(item => item.ChargedAmount).ThenBy(item => item.Id),
        ("AMOUNT", true) => query.OrderByDescending(item => item.ChargedAmount).ThenBy(item => item.Id),
        ("COUNTERPARTY", false) => query.OrderBy(item => item.Counterparty).ThenBy(item => item.Id),
        ("COUNTERPARTY", true) => query.OrderByDescending(item => item.Counterparty).ThenBy(item => item.Id),
        ("TYPE", false) => query.OrderBy(item => item.Type).ThenBy(item => item.Id),
        ("TYPE", true) => query.OrderByDescending(item => item.Type).ThenBy(item => item.Id),
        ("DIRECTION", false) => query.OrderBy(item => item.Direction).ThenBy(item => item.Id),
        ("DIRECTION", true) => query.OrderByDescending(item => item.Direction).ThenBy(item => item.Id),
        ("CURRENCY", false) => query.OrderBy(item => item.ChargedCurrency).ThenBy(item => item.Id),
        ("CURRENCY", true) => query.OrderByDescending(item => item.ChargedCurrency).ThenBy(item => item.Id),
        ("ID", false) => query.OrderBy(item => item.Id),
        ("ID", true) => query.OrderByDescending(item => item.Id),
        (_, false) => query.OrderBy(item => item.EffectiveDate).ThenBy(item => item.Id),
        _ => query.OrderByDescending(item => item.EffectiveDate).ThenBy(item => item.Id)
    };
}
