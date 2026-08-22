using System.Globalization;
using System.Text;
using PersonalFinance.Application.Imports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Imports;

public abstract class CsvStatementParserBase : IBankStatementParser
{
    public abstract BankProvider Bank { get; }
    protected abstract char Delimiter { get; }
    protected abstract IReadOnlyCollection<string> RequiredHeaders { get; }

    public async Task<ParsedStatement> ParseAsync(Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        using var reader = new StreamReader(content, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        var records = parseRecords(text, Delimiter);
        if (records.Count == 0) throw invalidFormat();
        var headers = records[0].Fields.Select((value, index) => new { Name = normalizeHeader(value), Index = index }).ToDictionary(item => item.Name, item => item.Index, StringComparer.OrdinalIgnoreCase);
        if (RequiredHeaders.Any(required => !headers.ContainsKey(normalizeHeader(required)))) throw invalidFormat();

        var rows = new List<ParsedStatementRow>();
        for (var index = 1; index < records.Count; index++)
        {
            if (records[index].Fields.All(string.IsNullOrWhiteSpace)) continue;
            rows.Add(mapRow(index + 1, records[index], headers));
        }

        return createStatement(rows, records.Skip(1).ToArray(), headers);
    }

    protected abstract ParsedStatementRow mapRow(int rowNumber, CsvRecord record, IReadOnlyDictionary<string, int> headers);
    protected abstract ParsedStatement createStatement(IReadOnlyList<ParsedStatementRow> rows, IReadOnlyList<CsvRecord> records, IReadOnlyDictionary<string, int> headers);

    protected static string? value(CsvRecord record, IReadOnlyDictionary<string, int> headers, string header)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(headers);
        if (!headers.TryGetValue(normalizeHeader(header), out var index) || index >= record.Fields.Count) return null;
        var result = record.Fields[index].Trim();
        return result.Length == 0 ? null : result;
    }

    protected static DateOnly? date(string? input, string[] formats, ICollection<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (input is not null && DateOnly.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)) return result;
        errors.Add("Effective date is invalid.");
        return null;
    }

    protected static decimal? number(string? input, CultureInfo culture, string field, ICollection<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (input is not null && decimal.TryParse(input, NumberStyles.Number | NumberStyles.AllowLeadingSign, culture, out var result)) return result;
        errors.Add($"{field} is invalid.");
        return null;
    }

    protected static Currency? currency(string? input, ICollection<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (Enum.TryParse<Currency>(input, true, out var result) && Enum.IsDefined(result)) return result;
        errors.Add("Currency is unsupported.");
        return null;
    }

    protected static TransactionDetails details(Guid accountId, DateOnly? effectiveDate, decimal? signedAmount, Currency? chargedCurrency, string? counterparty, string? reference, Money? originalAmount = null, Currency? originalCurrency = null)
    {
        TransactionDirection? direction = signedAmount.HasValue ? signedAmount.Value < 0 ? TransactionDirection.Outgoing : TransactionDirection.Incoming : null;
        TransactionType? type = direction == TransactionDirection.Outgoing ? TransactionType.Expense : direction == TransactionDirection.Incoming ? TransactionType.Income : null;
        return new TransactionDetails(accountId, effectiveDate, signedAmount.HasValue ? new Money(decimal.Abs(signedAmount.Value)) : null, chargedCurrency, direction, type, originalAmount, originalCurrency, counterparty, reference);
    }

    private static List<CsvRecord> parseRecords(string text, char delimiter)
    {
        var records = new List<CsvRecord>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var raw = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            raw.Append(character);
            if (character == '"')
            {
                if (quoted && index + 1 < text.Length && text[index + 1] == '"') { field.Append('"'); raw.Append(text[++index]); }
                else quoted = !quoted;
            }
            else if (character == delimiter && !quoted) { fields.Add(field.ToString()); field.Clear(); }
            else if ((character == '\r' || character == '\n') && !quoted)
            {
                if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n') raw.Append(text[++index]);
                fields.Add(field.ToString()); field.Clear();
                records.Add(new CsvRecord(fields.ToArray(), raw.ToString().TrimEnd('\r', '\n'))); fields.Clear(); raw.Clear();
            }
            else field.Append(character);
        }
        if (quoted) throw invalidFormat();
        if (field.Length > 0 || fields.Count > 0) { fields.Add(field.ToString()); records.Add(new CsvRecord(fields.ToArray(), raw.ToString())); }
        return records;
    }

    private static string normalizeHeader(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    private static InvalidDataException invalidFormat() => new("The CSV structure is not recognized for the selected bank.");

    protected sealed record CsvRecord(IReadOnlyList<string> Fields, string Raw);
}
