using System.Globalization;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Imports;

public sealed class BunqCsvStatementParser : CsvStatementParserBase
{
    public override BankProvider Bank => BankProvider.Bunq;
    protected override char Delimiter => ',';
    protected override IReadOnlyCollection<string> RequiredHeaders => ["Date", "Amount", "Currency", "Account", "Description"];

    protected override ParsedStatementRow mapRow(int rowNumber, CsvRecord record, IReadOnlyDictionary<string, int> headers)
    {
        var errors = new List<string>();
        var effectiveDate = date(value(record, headers, "Date"), ["yyyy-MM-dd", "dd-MM-yyyy"], errors);
        var amount = number(value(record, headers, "Amount"), CultureInfo.InvariantCulture, "Amount", errors);
        var rowCurrency = currency(value(record, headers, "Currency"), errors);
        var counterparty = value(record, headers, "Counterparty Name") ?? value(record, headers, "Counterparty IBAN");
        return new ParsedStatementRow(rowNumber, details(Guid.Empty, effectiveDate, amount, rowCurrency, counterparty, value(record, headers, "Description")), value(record, headers, "Transaction ID"), record.Raw, errors);
    }

    protected override ParsedStatement createStatement(IReadOnlyList<ParsedStatementRow> rows, IReadOnlyList<CsvRecord> records, IReadOnlyDictionary<string, int> headers)
    {
        var first = records.Count == 0 ? null : records[0];
        var last = records.Count == 0 ? null : records[^1];
        var firstBalance = parseOptional(first is null ? null : value(first, headers, "Balance"));
        var firstAmount = parseOptional(first is null ? null : value(first, headers, "Amount"));
        var opening = firstBalance.HasValue && firstAmount.HasValue ? firstBalance - firstAmount : null;
        return new ParsedStatement(first is null ? null : value(first, headers, "Account"), rows, opening, parseOptional(last is null ? null : value(last, headers, "Balance")), first is null ? null : parseOptionalCurrency(value(first, headers, "Currency")));
    }

    private static decimal? parseOptional(string? input) => decimal.TryParse(input, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static Currency? parseOptionalCurrency(string? input) => Enum.TryParse<Currency>(input, true, out var result) ? result : null;
}
