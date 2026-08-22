namespace PersonalFinance.Domain.Cashflow;

public sealed record TransactionDetails(
    Guid AccountId,
    DateOnly? EffectiveDate,
    Money? ChargedAmount,
    Currency? ChargedCurrency,
    TransactionDirection? Direction,
    TransactionType? Type,
    Money? OriginalAmount = null,
    Currency? OriginalCurrency = null,
    string? Counterparty = null,
    string? BankReference = null,
    string? Notes = null,
    Guid? CategoryId = null);
