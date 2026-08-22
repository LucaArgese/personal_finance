using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed record TransactionFilter(
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? AccountId = null,
    Guid? OwnerId = null,
    Guid? CategoryId = null,
    TransactionType? Type = null,
    TransactionDirection? Direction = null,
    Currency? Currency = null,
    string? Counterparty = null,
    int Page = 1,
    int PageSize = 50,
    string SortBy = "effectiveDate",
    bool Descending = true);
