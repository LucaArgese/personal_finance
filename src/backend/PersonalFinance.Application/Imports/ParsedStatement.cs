using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Imports;

public sealed record ParsedStatement(
    string? Iban,
    IReadOnlyList<ParsedStatementRow> Rows,
    decimal? OpeningBalance,
    decimal? ClosingBalance,
    Currency? BalanceCurrency);
