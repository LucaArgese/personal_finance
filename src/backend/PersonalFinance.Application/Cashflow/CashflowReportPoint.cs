using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed record CashflowReportPoint(string Period, Currency Currency, decimal Income, decimal Expenses, decimal NetCashflow);
