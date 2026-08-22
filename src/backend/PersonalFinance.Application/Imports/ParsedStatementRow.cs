using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Imports;

public sealed record ParsedStatementRow(
    int RowNumber,
    TransactionDetails Details,
    string? BankTransactionId,
    string RawCsvRow,
    IReadOnlyList<string> Errors);
