using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed class TransactionService(
    ITransactionRepository transactions,
    IBankAccountRepository accounts,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork)
{
    public async Task<Transaction> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await transactions.GetAsync(id, cancellationToken) ?? throw notFound(id);

    public Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        validateFilter(filter);
        return transactions.ListAsync(filter, cancellationToken);
    }

    public async Task<Transaction> UpdateAsync(Guid id, TransactionDetails details, Currency accountCurrency, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(details);
        return await updateAsync(id, details, accountCurrency, null, cancellationToken);
    }

    public async Task<Transaction> UpdateAsync(Guid id, TransactionDetails details, Currency accountCurrency, byte[] expectedConcurrencyToken, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(expectedConcurrencyToken);
        return await updateAsync(id, details, accountCurrency, expectedConcurrencyToken, cancellationToken);
    }

    public byte[] GetConcurrencyToken(Transaction transaction) => transactions.GetConcurrencyToken(transaction);

    private async Task<Transaction> updateAsync(Guid id, TransactionDetails details, Currency accountCurrency, byte[]? expectedConcurrencyToken, CancellationToken cancellationToken)
    {
        var transaction = await GetAsync(id, cancellationToken);
        if (expectedConcurrencyToken is not null) transactions.SetExpectedConcurrencyToken(transaction, expectedConcurrencyToken);
        var account = await accounts.GetAsync(details.AccountId, cancellationToken)
            ?? throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The selected bank account does not exist.");

        if (account.BalanceCurrency != accountCurrency)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The supplied account currency is not authoritative.");
        }

        if (details.CategoryId.HasValue)
        {
            var category = await categories.GetAsync(details.CategoryId.Value, cancellationToken)
                ?? throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The selected category does not exist.");
            if (!category.IsActive)
            {
                throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The selected category is inactive.");
            }
        }

        transaction.Correct(details, account.BalanceCurrency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return transaction;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "The disabled command remains an instance application-service contract for endpoint composition and future activation.")]
    public Task CreateDisabledAsync() => throw new ApplicationRuleException(ApplicationErrorCode.Disabled, "Manual transaction creation is disabled in V1.");

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "The disabled command remains an instance application-service contract for endpoint composition and future activation.")]
    public Task DeleteDisabledAsync() => throw new ApplicationRuleException(ApplicationErrorCode.Disabled, "Transaction deletion is disabled in V1.");

    private static void validateFilter(TransactionFilter filter)
    {
        if (filter.Page < 1 || filter.PageSize is < 1 or > 200 || filter.From > filter.To)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "Transaction paging or date range is invalid.");
        }

        string[] allowedSorts = ["effectiveDate", "amount", "counterparty", "type", "direction", "currency", "id"];
        if (!allowedSorts.Contains(filter.SortBy, StringComparer.OrdinalIgnoreCase))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The requested transaction sort field is not supported.");
        }
    }

    private static ApplicationRuleException notFound(Guid id) =>
        new(ApplicationErrorCode.NotFound, $"Transaction '{id}' was not found.");
}
