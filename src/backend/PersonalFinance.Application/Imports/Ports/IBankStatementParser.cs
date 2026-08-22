using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Parses one bank's CSV format into normalized rows and row-local errors without creating domain entities.</summary>
public interface IBankStatementParser
{
    BankProvider Bank { get; }
    Task<ParsedStatement> ParseAsync(Stream content, CancellationToken cancellationToken);
}
