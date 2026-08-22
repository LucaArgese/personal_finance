using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class ReportEndpoints
{
    public static RouteGroupBuilder MapReportEndpoints(this RouteGroupBuilder group)
    {
        var reports = group.MapGroup("/reports");
        reports.MapGet("/account-balances", async ([AsParameters] Filter query, ReportService service, CancellationToken token) => Results.Ok(await service.GetAccountBalancesAsync(query.ToFilter(), token)));
        reports.MapGet("/cash-flow", async ([AsParameters] Filter query, ReportGrouping grouping, ReportService service, CancellationToken token) => Results.Ok(await service.GetCashflowAsync(query.ToFilter(), grouping, token)));
        reports.MapGet("/categories", async ([AsParameters] Filter query, ReportService service, CancellationToken token) => Results.Ok(await service.GetCategoriesAsync(query.ToFilter(), token)));
        return group;
    }

    public sealed record Filter(DateOnly? From, DateOnly? To, Guid? AccountId, Guid? OwnerId, Guid? CategoryId, TransactionType? Type, TransactionDirection? Direction, Currency? Currency, string? Counterparty)
    {
        public TransactionFilter ToFilter() => new(From, To, AccountId, OwnerId, CategoryId, Type, Direction, Currency, Counterparty);
    }
}
