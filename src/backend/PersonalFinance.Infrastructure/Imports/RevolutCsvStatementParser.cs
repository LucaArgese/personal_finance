using System.Globalization;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Imports;

public sealed class RevolutCsvStatementParser : CsvStatementParserBase
{
    public override BankProvider Bank => BankProvider.Revolut;
    protected override char Delimiter => ',';
    protected override IReadOnlyCollection<string> RequiredHeaders => ["Type", "Completed Date", "Description", "Amount", "Currency", "State"];

    protected override ParsedStatementRow mapRow(int rowNumber, CsvRecord record, IReadOnlyDictionary<string, int> headers)
    {
        var errors = new List<string>();
        var completed = value(record, headers, "Completed Date");
        if (completed?.Length >= 10) completed = completed[..10];
        var effectiveDate = date(completed, ["yyyy-MM-dd", "dd/MM/yyyy"], errors);
        var amount = number(value(record, headers, "Amount"), CultureInfo.InvariantCulture, "Amount", errors);
        var rowCurrency = currency(value(record, headers, "Currency"), errors);
        if (!string.Equals(value(record, headers, "State"), "COMPLETED", StringComparison.OrdinalIgnoreCase)) errors.Add("Only completed Revolut transactions can be imported.");

        var originalValue = parseOptional(value(record, headers, "Original Amount"));
        var originalCurrency = parseOptionalCurrency(value(record, headers, "Original Currency"));
        if (originalValue.HasValue != originalCurrency.HasValue) errors.Add("Original amount and currency must be supplied together.");
        Money? originalAmount = originalValue.HasValue ? new Money(decimal.Abs(originalValue.Value)) : null;
        var reference = string.Join(" - ", new[] { value(record, headers, "Type"), value(record, headers, "Description") }.Where(item => item is not null));
        return new ParsedStatementRow(rowNumber, details(Guid.Empty, effectiveDate, amount, rowCurrency, value(record, headers, "Description"), reference, originalAmount, originalCurrency), value(record, headers, "Transaction ID"), record.Raw, errors);
    }

    protected override ParsedStatement createStatement(IReadOnlyList<ParsedStatementRow> rows, IReadOnlyList<CsvRecord> records, IReadOnlyDictionary<string, int> headers)
    {
        var first = records.Count == 0 ? null : records[0];
        var last = records.Count == 0 ? null : records[^1];
        var firstBalance = parseOptional(first is null ? null : value(first, headers, "Balance"));
        var firstAmount = parseOptional(first is null ? null : value(first, headers, "Amount"));
        var opening = firstBalance.HasValue && firstAmount.HasValue ? firstBalance - firstAmount : null;
        return new ParsedStatement(first is null ? null : value(first, headers, "IBAN"), rows, opening, parseOptional(last is null ? null : value(last, headers, "Balance")), first is null ? null : parseOptionalCurrency(value(first, headers, "Currency")));
    }

    private static decimal? parseOptional(string? input) => decimal.TryParse(input, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static Currency? parseOptionalCurrency(string? input) => Enum.TryParse<Currency>(input, true, out var result) ? result : null;
}
