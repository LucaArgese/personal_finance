using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Imports;

public sealed class BankStatementParserResolver(IEnumerable<IBankStatementParser> parsers) : IBankStatementParserResolver
{
    private readonly IReadOnlyDictionary<BankProvider, IBankStatementParser> parsersByBank = parsers.ToDictionary(parser => parser.Bank);

    public IBankStatementParser Resolve(BankProvider bank) =>
        parsersByBank.TryGetValue(bank, out var parser)
            ? parser
            : throw new InvalidOperationException("No CSV parser is configured for the selected bank.");
}
