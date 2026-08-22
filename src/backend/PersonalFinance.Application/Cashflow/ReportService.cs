using PersonalFinance.Application.Cashflow.Ports;

namespace PersonalFinance.Application.Cashflow;

public sealed class ReportService(ICashflowReportReader reports)
{
    public Task<IReadOnlyDictionary<Guid, decimal>> GetAccountBalancesAsync(TransactionFilter filter, CancellationToken cancellationToken) =>
        reports.GetAccountBalancesAsync(filter, cancellationToken);

    public Task<IReadOnlyList<CashflowReportPoint>> GetCashflowAsync(TransactionFilter filter, ReportGrouping grouping, CancellationToken cancellationToken) =>
        reports.GetCashflowAsync(filter, grouping, cancellationToken);

    public Task<IReadOnlyList<CategoryReportPoint>> GetCategoriesAsync(TransactionFilter filter, CancellationToken cancellationToken) =>
        reports.GetCategoriesAsync(filter, cancellationToken);
}
