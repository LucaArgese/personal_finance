using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class ReportServiceTests
{
    [TestMethod]
    public async Task ReportingUseCasePreservesEverySupportedFilterGroupingAndCurrencyBucket()
    {
        // Scenario: a fully filtered household report requests day, month, and year views; the application forwards explicit semantics and preserves separate EUR/USD totals from the report port.
        var reader = new RecordingReportReader();
        var service = new ReportService(reader);
        var filter = new TransactionFilter(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TransactionType.Expense, TransactionDirection.Outgoing, Currency.Eur, "Example");

        var balances = await service.GetAccountBalancesAsync(filter, CancellationToken.None);
        var day = await service.GetCashflowAsync(filter, ReportGrouping.Day, CancellationToken.None);
        await service.GetCashflowAsync(filter, ReportGrouping.Month, CancellationToken.None);
        await service.GetCashflowAsync(filter, ReportGrouping.Year, CancellationToken.None);
        var categories = await service.GetCategoriesAsync(filter, CancellationToken.None);

        Assert.AreSame(filter, reader.Filters[0]);
        CollectionAssert.AreEqual(new[] { ReportGrouping.Day, ReportGrouping.Month, ReportGrouping.Year }, reader.Groupings);
        Assert.HasCount(2, day);
        Assert.IsTrue(day.Select(item => item.Currency).SequenceEqual([Currency.Eur, Currency.Usd]));
        Assert.AreEqual(25m, balances[filter.AccountId!.Value]);
        Assert.AreEqual(Category.NotCategorizedId, categories.Single().CategoryId);
    }

    private sealed class RecordingReportReader : ICashflowReportReader
    {
        public List<TransactionFilter> Filters { get; } = [];
        public List<ReportGrouping> Groupings { get; } = [];

        public Task<IReadOnlyDictionary<Guid, decimal>> GetAccountBalancesAsync(TransactionFilter filter, CancellationToken cancellationToken)
        {
            Filters.Add(filter);
            return Task.FromResult<IReadOnlyDictionary<Guid, decimal>>(new Dictionary<Guid, decimal> { [filter.AccountId!.Value] = 25m });
        }

        public Task<IReadOnlyList<CashflowReportPoint>> GetCashflowAsync(TransactionFilter filter, ReportGrouping grouping, CancellationToken cancellationToken)
        {
            Filters.Add(filter); Groupings.Add(grouping);
            return Task.FromResult<IReadOnlyList<CashflowReportPoint>>([new("2026", Currency.Eur, 10, 5, 5), new("2026", Currency.Usd, 20, 2, 18)]);
        }

        public Task<IReadOnlyList<CategoryReportPoint>> GetCategoriesAsync(TransactionFilter filter, CancellationToken cancellationToken)
        {
            Filters.Add(filter);
            return Task.FromResult<IReadOnlyList<CategoryReportPoint>>([new(Category.NotCategorizedId, "Not Categorized", Currency.Eur, 10, 0)]);
        }
    }
}
