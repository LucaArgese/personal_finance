using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed record CategoryReportPoint(Guid CategoryId, string CategoryName, Currency Currency, decimal Income, decimal Expenses);
