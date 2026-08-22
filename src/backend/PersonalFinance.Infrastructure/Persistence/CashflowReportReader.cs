using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class CashflowReportReader(CashflowDbContext context) : ICashflowReportReader
{
    public async Task<IReadOnlyDictionary<Guid, decimal>> GetAccountBalancesAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = buildWhere(filter, "t");
        var checkpointParameter = parameter(query.Values.Count);
        query.Values.Add(filter.To.HasValue ? filter.To.Value : DBNull.Value);
        var sql = $$"""
            SELECT a.Id AS AccountId, COALESCE(cp.Balance, 0) + COALESCE(SUM(CASE WHEN t.Direction = 'Incoming' THEN t.ChargedAmount WHEN t.Direction = 'Outgoing' THEN -t.ChargedAmount ELSE 0 END), 0) AS Balance
            FROM cashflow.BankAccounts a
            OUTER APPLY (SELECT TOP (1) c.Balance, c.Date FROM imports.BalanceCheckpoints c WHERE c.AccountId = a.Id AND ({{checkpointParameter}} IS NULL OR c.Date <= {{checkpointParameter}}) ORDER BY c.Date DESC, c.Id DESC) cp
            LEFT JOIN cashflow.Transactions t ON t.AccountId = a.Id AND t.Status = 'Valid' AND (cp.Date IS NULL OR t.EffectiveDate > cp.Date) AND {{query.Sql}}
            GROUP BY a.Id, cp.Balance
            ORDER BY a.Id
            """;
        var rows = await context.Database.SqlQueryRaw<AccountBalanceRow>(sql, [.. query.Values]).ToListAsync(cancellationToken);
        var accounts = context.BankAccounts.AsNoTracking().AsQueryable();
        if (filter.AccountId.HasValue) accounts = accounts.Where(item => item.Id == filter.AccountId);
        if (filter.OwnerId.HasValue) accounts = accounts.Where(item => context.BankAccountOwners.Any(owner => owner.AccountId == item.Id && owner.MemberId == filter.OwnerId));
        if (filter.Currency.HasValue) accounts = accounts.Where(item => item.BalanceCurrency == filter.Currency);
        var includedIds = await accounts.Select(item => item.Id).ToHashSetAsync(cancellationToken);
        return rows.Where(row => includedIds.Contains(row.AccountId)).ToDictionary(row => row.AccountId, row => row.Balance);
    }

    public async Task<IReadOnlyList<CashflowReportPoint>> GetCashflowAsync(TransactionFilter filter, ReportGrouping grouping, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = buildWhere(filter, "t");
        var periodSql = grouping switch
        {
            ReportGrouping.Day => "CONVERT(char(10), t.EffectiveDate, 23)",
            ReportGrouping.Month => "CONVERT(char(7), t.EffectiveDate, 23)",
            ReportGrouping.Year => "CONVERT(char(4), YEAR(t.EffectiveDate))",
            _ => throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The report grouping is not supported.")
        };
        var sql = $$"""
            SELECT {{periodSql}} AS Period, t.ChargedCurrency AS CurrencyText,
                   SUM(CASE WHEN t.Type = 'Income' THEN t.ChargedAmount ELSE 0 END) AS Income,
                   SUM(CASE WHEN t.Type = 'Expense' THEN t.ChargedAmount ELSE 0 END) AS Expenses
            FROM cashflow.Transactions t
            WHERE t.Status = 'Valid' AND t.Type IN ('Income', 'Expense') AND {{query.Sql}}
            GROUP BY {{periodSql}}, t.ChargedCurrency
            ORDER BY Period, CurrencyText
            """;
        var rows = await context.Database.SqlQueryRaw<CashflowRow>(sql, [.. query.Values]).ToListAsync(cancellationToken);
        return rows.Select(row => new CashflowReportPoint(row.Period, Enum.Parse<Currency>(row.CurrencyText), row.Income, row.Expenses, row.Income - row.Expenses)).ToList();
    }

    public async Task<IReadOnlyList<CategoryReportPoint>> GetCategoriesAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = buildWhere(filter, "t");
        var sql = $$"""
            SELECT COALESCE(c.ParentId, c.Id) AS CategoryId, COALESCE(p.Name, c.Name) AS CategoryName, t.ChargedCurrency AS CurrencyText,
                   SUM(CASE WHEN t.Type = 'Income' THEN t.ChargedAmount ELSE 0 END) AS Income,
                   SUM(CASE WHEN t.Type = 'Expense' THEN t.ChargedAmount ELSE 0 END) AS Expenses
            FROM cashflow.Transactions t
            INNER JOIN cashflow.Categories c ON c.Id = t.CategoryId
            LEFT JOIN cashflow.Categories p ON p.Id = c.ParentId
            WHERE t.Status = 'Valid' AND t.Type IN ('Income', 'Expense') AND {{query.Sql}}
            GROUP BY COALESCE(c.ParentId, c.Id), COALESCE(p.Name, c.Name), t.ChargedCurrency
            ORDER BY CategoryName, CurrencyText
            """;
        var rows = await context.Database.SqlQueryRaw<CategoryRow>(sql, [.. query.Values]).ToListAsync(cancellationToken);
        return rows.Select(row => new CategoryReportPoint(row.CategoryId, row.CategoryName, Enum.Parse<Currency>(row.CurrencyText), row.Income, row.Expenses)).ToList();
    }

    /// <summary>Builds a fixed allow-list of parameterized predicates; identifiers come only from this adapter and values never enter SQL text.</summary>
    private static SqlFilter buildWhere(TransactionFilter filter, string alias)
    {
        var clauses = new List<string> { $"{alias}.EffectiveDate IS NOT NULL", $"{alias}.ChargedAmount IS NOT NULL", $"{alias}.ChargedCurrency IS NOT NULL" };
        var values = new List<object>();
        add(filter.From, $"{alias}.EffectiveDate >=", clauses, values);
        add(filter.To, $"{alias}.EffectiveDate <=", clauses, values);
        add(filter.AccountId, $"{alias}.AccountId =", clauses, values);
        if (filter.OwnerId.HasValue)
        {
            clauses.Add($"EXISTS (SELECT 1 FROM cashflow.BankAccountOwners o WHERE o.AccountId = {alias}.AccountId AND o.MemberId = {parameter(values.Count)})");
            values.Add(filter.OwnerId.Value);
        }
        add(filter.CategoryId, $"{alias}.CategoryId =", clauses, values);
        add(filter.Type?.ToString(), $"{alias}.Type =", clauses, values);
        add(filter.Direction?.ToString(), $"{alias}.Direction =", clauses, values);
        add(filter.Currency?.ToString(), $"{alias}.ChargedCurrency =", clauses, values);
        if (!string.IsNullOrWhiteSpace(filter.Counterparty))
        {
            clauses.Add($"{alias}.Counterparty LIKE {parameter(values.Count)}");
            values.Add($"%{filter.Counterparty.Trim()}%");
        }
        return new SqlFilter(string.Join(" AND ", clauses), values);
    }

    private static void add(object? value, string expression, List<string> clauses, List<object> values)
    {
        if (value is null) return;
        clauses.Add($"{expression} {parameter(values.Count)}");
        values.Add(value);
    }

    private static string parameter(int index) => $"{{{index}}}";

    private sealed record SqlFilter(string Sql, List<object> Values);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "EF Core materializes this raw-SQL projection through reflection.")]
    private sealed record AccountBalanceRow(Guid AccountId, decimal Balance);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "EF Core materializes this raw-SQL projection through reflection.")]
    private sealed record CashflowRow(string Period, string CurrencyText, decimal Income, decimal Expenses);
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "EF Core materializes this raw-SQL projection through reflection.")]
    private sealed record CategoryRow(Guid CategoryId, string CategoryName, string CurrencyText, decimal Income, decimal Expenses);
}
