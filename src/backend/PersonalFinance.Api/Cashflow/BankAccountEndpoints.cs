using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class BankAccountEndpoints
{
    public static RouteGroupBuilder MapBankAccountEndpoints(this RouteGroupBuilder group)
    {
        var accounts = group.MapGroup("/bank-accounts");
        accounts.MapPost("/", async (Request request, BankAccountService service, CancellationToken token) =>
        {
            var account = await service.CreateAsync(request.Bank, request.Iban, request.Currency, request.OwnerIds, token);
            return Results.Created($"/api/v1/cashflow/bank-accounts/{account.Id}", map(account));
        });
        accounts.MapGet("/{id:guid}", async (Guid id, BankAccountService service, ReportService reports, CancellationToken token) => Results.Ok(await mapWithBalance(await service.GetAsync(id, token), reports, token)));
        accounts.MapGet("/", async (BankAccountService service, CancellationToken token) => Results.Ok((await service.ListAsync(token)).Select(map)));
        accounts.MapPut("/{id:guid}", async (Guid id, Request request, BankAccountService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.Bank, request.Iban, request.Currency, request.OwnerIds, token))));
        accounts.MapDelete("/{id:guid}", async (Guid id, BankAccountService service, CancellationToken token) => { await service.DeleteAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(BankAccount account) => new(account.Id, account.Bank, account.Iban.Value, account.BalanceCurrency, account.OwnerIds.Order().ToArray(), null);
    private static async Task<Response> mapWithBalance(BankAccount account, ReportService reports, CancellationToken token)
    {
        var balances = await reports.GetAccountBalancesAsync(new TransactionFilter(AccountId: account.Id), token);
        return map(account) with { Balance = balances.GetValueOrDefault(account.Id) };
    }

    public sealed record Request(BankProvider Bank, string Iban, Currency Currency, Guid[] OwnerIds);
    public sealed record Response(Guid Id, BankProvider Bank, string Iban, Currency Currency, Guid[] OwnerIds, decimal? Balance);
}
