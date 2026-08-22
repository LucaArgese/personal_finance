using System.Globalization;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Imports;

public sealed class AbnAmroCsvStatementParser : CsvStatementParserBase
{
    private static readonly CultureInfo Dutch = CultureInfo.GetCultureInfo("nl-NL");
    public override BankProvider Bank => BankProvider.AbnAmro;
    protected override char Delimiter => ';';
    protected override IReadOnlyCollection<string> RequiredHeaders => ["accountNumber", "currency", "transactionDate", "amount", "description"];

    protected override ParsedStatementRow mapRow(int rowNumber, CsvRecord record, IReadOnlyDictionary<string, int> headers)
    {
        var errors = new List<string>();
        var effectiveDate = date(value(record, headers, "transactionDate"), ["yyyyMMdd", "dd-MM-yyyy", "yyyy-MM-dd"], errors);
        var amount = number(value(record, headers, "amount"), Dutch, "Amount", errors);
        var rowCurrency = currency(value(record, headers, "currency"), errors);
        var counterparty = value(record, headers, "counterpartyName") ?? value(record, headers, "counterpartyAccount");
        var reference = value(record, headers, "description");
        return new ParsedStatementRow(rowNumber, details(Guid.Empty, effectiveDate, amount, rowCurrency, counterparty, reference), value(record, headers, "transactionId"), record.Raw, errors);
    }

    protected override ParsedStatement createStatement(IReadOnlyList<ParsedStatementRow> rows, IReadOnlyList<CsvRecord> records, IReadOnlyDictionary<string, int> headers)
    {
        var first = records.Count == 0 ? null : records[0];
        var last = records.Count == 0 ? null : records[^1];
        var iban = first is null ? null : value(first, headers, "accountNumber");
        var opening = parseOptional(first is null ? null : value(first, headers, "balanceBefore"), Dutch);
        var closing = parseOptional(last is null ? null : value(last, headers, "balanceAfter"), Dutch);
        var balanceCurrency = first is null ? null : parseOptionalCurrency(value(first, headers, "currency"));
        return new ParsedStatement(iban, rows, opening, closing, balanceCurrency);
    }

    private static decimal? parseOptional(string? input, CultureInfo culture) => decimal.TryParse(input, NumberStyles.Number | NumberStyles.AllowLeadingSign, culture, out var result) ? result : null;
    private static Currency? parseOptionalCurrency(string? input) => Enum.TryParse<Currency>(input, true, out var result) ? result : null;
}
