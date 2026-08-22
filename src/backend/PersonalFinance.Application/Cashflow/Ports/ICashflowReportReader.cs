using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Reads provider-translated balances and aggregate Cash Flow reports without exposing persistence query types.</summary>
public interface ICashflowReportReader
{
    Task<IReadOnlyDictionary<Guid, decimal>> GetAccountBalancesAsync(TransactionFilter filter, CancellationToken cancellationToken);
    Task<IReadOnlyList<CashflowReportPoint>> GetCashflowAsync(TransactionFilter filter, ReportGrouping grouping, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategoryReportPoint>> GetCategoriesAsync(TransactionFilter filter, CancellationToken cancellationToken);
}
