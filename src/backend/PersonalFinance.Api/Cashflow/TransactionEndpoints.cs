using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class TransactionEndpoints
{
    public static RouteGroupBuilder MapTransactionEndpoints(this RouteGroupBuilder group)
    {
        var transactions = group.MapGroup("/transactions");
        transactions.MapGet("/{id:guid}", async (Guid id, TransactionService service, CancellationToken token) => Results.Ok(map(await service.GetAsync(id, token))));
        transactions.MapGet("/", async ([AsParameters] Query query, TransactionService service, CancellationToken token) =>
        {
            var page = await service.ListAsync(query.ToFilter(), token);
            return Results.Ok(new PageResponse(page.Items.Select(map).ToArray(), page.Page, page.PageSize, page.TotalCount));
        });
        transactions.MapPut("/{id:guid}", async (Guid id, UpdateRequest request, TransactionService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.ToDetails(), request.AccountCurrency, token))));
        transactions.MapPut("/{id:guid}/review", async (Guid id, UpdateRequest request, TransactionService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.ToDetails(), request.AccountCurrency, token))));
        transactions.MapPost("/", async (TransactionService service) => await service.CreateDisabledAsync());
        transactions.MapDelete("/{id:guid}", async (TransactionService service) => await service.DeleteDisabledAsync());
        transactions.MapPost("/transfers", async (TransferRequest request, TransferService service, CancellationToken token) => Results.Ok(await service.PairAsync(request.OutgoingTransactionId, request.IncomingTransactionId, token)));
        transactions.MapDelete("/transfers/{id:guid}", async (Guid id, TransferService service, CancellationToken token) => { await service.UnlinkAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(Transaction item) => new(item.Id, item.ImportBatchId, item.SourceRowNumber, item.AccountId, item.EffectiveDate, item.ChargedAmount?.Amount, item.ChargedCurrency, item.Direction, item.Type, item.OriginalAmount?.Amount, item.OriginalCurrency, item.Counterparty, item.BankReference, item.Notes, item.CategoryId, item.Status, item.BankTransactionId, item.InternalTransferId, item.ValidationErrors);

    public sealed record Query(DateOnly? From, DateOnly? To, Guid? AccountId, Guid? OwnerId, Guid? CategoryId, TransactionType? Type, TransactionDirection? Direction, Currency? Currency, string? Counterparty, int Page = 1, int PageSize = 50, string SortBy = "effectiveDate", bool Descending = true)
    {
        public TransactionFilter ToFilter() => new(From, To, AccountId, OwnerId, CategoryId, Type, Direction, Currency, Counterparty, Page, PageSize, SortBy, Descending);
    }
    public sealed record UpdateRequest(Guid AccountId, DateOnly? EffectiveDate, decimal? ChargedAmount, Currency? ChargedCurrency, TransactionDirection? Direction, TransactionType? Type, decimal? OriginalAmount, Currency? OriginalCurrency, string? Counterparty, string? BankReference, string? Notes, Guid? CategoryId, Currency AccountCurrency)
    {
        public TransactionDetails ToDetails() => new(AccountId, EffectiveDate, ChargedAmount.HasValue ? new Money(ChargedAmount.Value) : null, ChargedCurrency, Direction, Type, OriginalAmount.HasValue ? new Money(OriginalAmount.Value) : null, OriginalCurrency, Counterparty, BankReference, Notes, CategoryId);
    }
    public sealed record TransferRequest(Guid OutgoingTransactionId, Guid IncomingTransactionId);
    public sealed record PageResponse(Response[] Items, int Page, int PageSize, int TotalCount);
    public sealed record Response(Guid Id, Guid ImportBatchId, int SourceRowNumber, Guid AccountId, DateOnly? EffectiveDate, decimal? ChargedAmount, Currency? ChargedCurrency, TransactionDirection? Direction, TransactionType? Type, decimal? OriginalAmount, Currency? OriginalCurrency, string? Counterparty, string? BankReference, string? Notes, Guid? CategoryId, TransactionStatus Status, string? BankTransactionId, Guid? InternalTransferId, IReadOnlyList<string> ValidationErrors);
}
