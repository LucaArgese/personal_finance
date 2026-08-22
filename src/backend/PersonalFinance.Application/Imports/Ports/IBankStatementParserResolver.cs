using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Resolves the built-in CSV mapping strategy for a supported bank.</summary>
public interface IBankStatementParserResolver
{
    IBankStatementParser Resolve(BankProvider bank);
}
