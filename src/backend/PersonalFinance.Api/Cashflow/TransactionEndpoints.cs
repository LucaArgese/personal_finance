using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class TransactionEndpoints
{
    public static RouteGroupBuilder MapTransactionEndpoints(this RouteGroupBuilder group)
    {
        var transactions = group.MapGroup("/transactions");
        transactions.MapGet("/{id:guid}", async (Guid id, TransactionService service, CancellationToken token) => Results.Ok(map(await service.GetAsync(id, token), service)));
        transactions.MapGet("/", async ([AsParameters] Query query, TransactionService service, CancellationToken token) =>
        {
            var page = await service.ListAsync(query.ToFilter(), token);
            return Results.Ok(new PageResponse(page.Items.Select(item => map(item, service)).ToArray(), page.Page, page.PageSize, page.TotalCount));
        });
        transactions.MapPut("/{id:guid}", async (Guid id, UpdateRequest request, TransactionService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.ToDetails(), request.AccountCurrency, request.Token(), token), service)));
        transactions.MapPut("/{id:guid}/review", async (Guid id, UpdateRequest request, TransactionService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.ToDetails(), request.AccountCurrency, request.Token(), token), service)));
        transactions.MapPost("/", async (TransactionService service) => await service.CreateDisabledAsync()).WithDescription("Disabled in V1. Manual transaction creation returns HTTP 405.");
        transactions.MapDelete("/{id:guid}", async (TransactionService service) => await service.DeleteDisabledAsync()).WithDescription("Disabled in V1. Transaction deletion returns HTTP 405.");
        transactions.MapPost("/transfers", async (TransferRequest request, TransferService service, CancellationToken token) =>
        {
            var transfer = await service.PairAsync(request.OutgoingTransactionId, request.IncomingTransactionId, token);
            return Results.Ok(new TransferResponse(transfer.Id, transfer.OutgoingTransactionId, transfer.IncomingTransactionId));
        });
        transactions.MapDelete("/transfers/{id:guid}", async (Guid id, TransferService service, CancellationToken token) => { await service.UnlinkAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(Transaction item, TransactionService? service = null) => new(item.Id, item.ImportBatchId, item.SourceRowNumber, item.AccountId, item.EffectiveDate, item.ChargedAmount?.Amount, item.ChargedCurrency, item.Direction, item.Type, item.OriginalAmount?.Amount, item.OriginalCurrency, item.Counterparty, item.BankReference, item.Notes, item.CategoryId, item.Status, item.BankTransactionId, item.InternalTransferId, item.ValidationErrors, service is null ? null : Convert.ToBase64String(service.GetConcurrencyToken(item)));

    public sealed record Query(DateOnly? From, DateOnly? To, Guid? AccountId, Guid? OwnerId, Guid? CategoryId, TransactionType? Type, TransactionDirection? Direction, Currency? Currency, string? Counterparty, int Page = 1, int PageSize = 50, string SortBy = "effectiveDate", bool Descending = true)
    {
        public TransactionFilter ToFilter() => new(From, To, AccountId, OwnerId, CategoryId, Type, Direction, Currency, Counterparty, Page, PageSize, SortBy, Descending);
    }
    public sealed record UpdateRequest(Guid AccountId, DateOnly? EffectiveDate, decimal? ChargedAmount, Currency? ChargedCurrency, TransactionDirection? Direction, TransactionType? Type, decimal? OriginalAmount, Currency? OriginalCurrency, string? Counterparty, string? BankReference, string? Notes, Guid? CategoryId, Currency AccountCurrency, string ConcurrencyToken)
    {
        public TransactionDetails ToDetails() => new(AccountId, EffectiveDate, ChargedAmount.HasValue ? new Money(ChargedAmount.Value) : null, ChargedCurrency, Direction, Type, OriginalAmount.HasValue ? new Money(OriginalAmount.Value) : null, OriginalCurrency, Counterparty, BankReference, Notes, CategoryId);
        public byte[] Token()
        {
            try { return Convert.FromBase64String(ConcurrencyToken); }
            catch (FormatException) { throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The concurrency token is invalid."); }
        }
    }
    public sealed record TransferRequest(Guid OutgoingTransactionId, Guid IncomingTransactionId);
    public sealed record TransferResponse(Guid Id, Guid OutgoingTransactionId, Guid IncomingTransactionId);
    public sealed record PageResponse(Response[] Items, int Page, int PageSize, int TotalCount);
    public sealed record Response(Guid Id, Guid ImportBatchId, int SourceRowNumber, Guid AccountId, DateOnly? EffectiveDate, decimal? ChargedAmount, Currency? ChargedCurrency, TransactionDirection? Direction, TransactionType? Type, decimal? OriginalAmount, Currency? OriginalCurrency, string? Counterparty, string? BankReference, string? Notes, Guid? CategoryId, TransactionStatus Status, string? BankTransactionId, Guid? InternalTransferId, IReadOnlyList<string> ValidationErrors, string? ConcurrencyToken);
}
