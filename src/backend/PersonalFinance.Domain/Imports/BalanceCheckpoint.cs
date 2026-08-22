using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Imports;

public sealed class BalanceCheckpoint
{
    private BalanceCheckpoint(Guid id, Guid importBatchId, Guid accountId, DateOnly date, decimal balance, Currency currency, bool isOpening)
    {
        if (id == Guid.Empty || importBatchId == Guid.Empty || accountId == Guid.Empty)
        {
            throw new DomainRuleException("Balance checkpoint IDs cannot be empty.");
        }

        Id = id;
        ImportBatchId = importBatchId;
        AccountId = accountId;
        Date = date;
        Balance = decimal.Round(balance, 4, MidpointRounding.ToEven);
        Currency = currency;
        IsOpening = isOpening;
    }

    private BalanceCheckpoint()
    {
    }

    public Guid Id { get; private set; }

    public Guid ImportBatchId { get; private set; }

    public Guid AccountId { get; private set; }

    public DateOnly Date { get; private set; }

    public decimal Balance { get; private set; }

    public Currency Currency { get; private set; }

    public bool IsOpening { get; private set; }

    public static BalanceCheckpoint Create(Guid id, Guid importBatchId, Guid accountId, DateOnly date, decimal balance, Currency currency, bool isOpening) =>
        new(id, importBatchId, accountId, date, balance, currency, isOpening);
}
