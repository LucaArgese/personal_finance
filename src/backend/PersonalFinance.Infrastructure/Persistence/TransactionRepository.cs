using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class TransactionRepository(CashflowDbContext context) : ITransactionRepository
{
    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken) => context.Transactions.AddAsync(transaction, cancellationToken).AsTask();

    public Task<Transaction?> GetAsync(Guid id, CancellationToken cancellationToken) => context.Transactions.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        var query = ApplyFilter(context.Transactions.AsNoTracking(), filter);
        var total = await query.CountAsync(cancellationToken);
        query = applyOrdering(query, filter.SortBy, filter.Descending);
        var items = await query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<Transaction>(items, filter.Page, filter.PageSize, total);
    }

    public Task<Transaction?> FindByBankTransactionIdAsync(Guid accountId, string bankTransactionId, CancellationToken cancellationToken) =>
        context.Transactions.SingleOrDefaultAsync(item => item.AccountId == accountId && item.BankTransactionId == bankTransactionId && item.Status == TransactionStatus.Valid, cancellationToken);

    public Task<bool> FingerprintExistsAsync(Guid accountId, string fingerprint, int version, CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(item => item.AccountId == accountId && item.DuplicateFingerprint == fingerprint && item.FingerprintVersion == version, cancellationToken);

    public async Task<IReadOnlyList<Transaction>> FindTransferCandidatesAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        if (!transaction.EffectiveDate.HasValue || !transaction.ChargedAmount.HasValue || !transaction.ChargedCurrency.HasValue || !transaction.Direction.HasValue) return [];
        var opposite = transaction.Direction == TransactionDirection.Incoming ? TransactionDirection.Outgoing : TransactionDirection.Incoming;
        return await context.Transactions
            .Where(item => item.Id != transaction.Id && item.AccountId != transaction.AccountId && item.EffectiveDate == transaction.EffectiveDate && item.ChargedAmount == transaction.ChargedAmount && item.ChargedCurrency == transaction.ChargedCurrency && item.Direction == opposite && item.Status == TransactionStatus.Valid && item.InternalTransferId == null)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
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

    private static IQueryable<Transaction> applyOrdering(IQueryable<Transaction> query, string sortBy, bool descending) => (sortBy.ToLowerInvariant(), descending) switch
    {
        ("amount", false) => query.OrderBy(item => item.ChargedAmount).ThenBy(item => item.Id),
        ("amount", true) => query.OrderByDescending(item => item.ChargedAmount).ThenBy(item => item.Id),
        ("counterparty", false) => query.OrderBy(item => item.Counterparty).ThenBy(item => item.Id),
        ("counterparty", true) => query.OrderByDescending(item => item.Counterparty).ThenBy(item => item.Id),
        ("type", false) => query.OrderBy(item => item.Type).ThenBy(item => item.Id),
        ("type", true) => query.OrderByDescending(item => item.Type).ThenBy(item => item.Id),
        ("direction", false) => query.OrderBy(item => item.Direction).ThenBy(item => item.Id),
        ("direction", true) => query.OrderByDescending(item => item.Direction).ThenBy(item => item.Id),
        ("currency", false) => query.OrderBy(item => item.ChargedCurrency).ThenBy(item => item.Id),
        ("currency", true) => query.OrderByDescending(item => item.ChargedCurrency).ThenBy(item => item.Id),
        ("id", false) => query.OrderBy(item => item.Id),
        ("id", true) => query.OrderByDescending(item => item.Id),
        (_, false) => query.OrderBy(item => item.EffectiveDate).ThenBy(item => item.Id),
        _ => query.OrderByDescending(item => item.EffectiveDate).ThenBy(item => item.Id)
    };
}
