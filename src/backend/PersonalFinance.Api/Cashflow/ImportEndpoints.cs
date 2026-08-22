using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Api.Cashflow;

public static class ImportEndpoints
{
    public static RouteGroupBuilder MapImportEndpoints(this RouteGroupBuilder group)
    {
        var imports = group.MapGroup("/imports");
        imports.MapPost("/", async (Guid accountId, IFormFile file, QueueImportService service, CancellationToken token) =>
        {
            await using var content = file.OpenReadStream();
            var id = await service.QueueAsync(accountId, file.FileName, content, token);
            var location = $"/api/v1/cashflow/imports/{id}";
            return Results.Accepted(location, new QueuedResponse(id, location));
        }).DisableAntiforgery();
        imports.MapGet("/{id:guid}", async (Guid id, ImportBatchService service, CancellationToken token) => Results.Ok(map(await service.GetAsync(id, token))));
        imports.MapGet("/", async (int page, int pageSize, ImportBatchService service, CancellationToken token) =>
        {
            var result = await service.ListAsync(page == 0 ? 1 : page, pageSize == 0 ? 50 : pageSize, token);
            return Results.Ok(new PageResponse(result.Items.Select(map).ToArray(), result.Page, result.PageSize, result.TotalCount));
        });
        imports.MapPost("/{id:guid}/retry", async (Guid id, ImportBatchService service, CancellationToken token) => { await service.RetryAsync(id, token); return Results.Accepted($"/api/v1/cashflow/imports/{id}", new QueuedResponse(id, $"/api/v1/cashflow/imports/{id}")); });
        imports.MapDelete("/{id:guid}", async (Guid id, ImportBatchService service, CancellationToken token) => { await service.DeleteAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(ImportBatch batch) => new(batch.Id, batch.AccountId, batch.Bank.ToString(), batch.OriginalFilename, batch.Status, batch.QueuedAtUtc, batch.StartedAtUtc, batch.CompletedAtUtc, batch.TotalRows, batch.ValidRows, batch.NeedsReviewRows, batch.DuplicateRows, batch.ConflictRows, batch.StatementStartDate, batch.StatementEndDate, batch.ReconciliationStatus, batch.Outcome, batch.Attempts.Select(attempt => new AttemptResponse(attempt.AttemptNumber, attempt.StartedAtUtc, attempt.EndedAtUtc, attempt.Succeeded, attempt.ErrorSummary)).ToArray());
    public sealed record QueuedResponse(Guid BatchId, string StatusLocation);
    public sealed record PageResponse(Response[] Items, int Page, int PageSize, int TotalCount);
    public sealed record AttemptResponse(int AttemptNumber, DateTimeOffset StartedAtUtc, DateTimeOffset? EndedAtUtc, bool Succeeded, string? ErrorSummary);
    public sealed record Response(Guid Id, Guid AccountId, string Bank, string OriginalFilename, ImportBatchStatus Status, DateTimeOffset QueuedAtUtc, DateTimeOffset? StartedAtUtc, DateTimeOffset? CompletedAtUtc, int TotalRows, int ValidRows, int NeedsReviewRows, int DuplicateRows, int ConflictRows, DateOnly? StatementStartDate, DateOnly? StatementEndDate, ReconciliationStatus ReconciliationStatus, string? Outcome, AttemptResponse[] Attempts);
}
