using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Imports;

public sealed class ImportBatchService(
    IImportBatchRepository batches,
    IImportFileStore files,
    IIdentifierGenerator identifiers,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task<ImportBatch> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await batches.GetAsync(id, cancellationToken)
        ?? throw new ApplicationRuleException(ApplicationErrorCode.NotFound, $"Import batch '{id}' was not found.");

    public Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 200)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "Import-batch paging is invalid.");
        }

        return batches.ListAsync(page, pageSize, cancellationToken);
    }

    public async Task<ImportAttempt> StartAttemptAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await GetAsync(id, cancellationToken);
        var attempt = batch.StartAttempt(identifiers.NewId(), clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return attempt;
    }

    public async Task FailAttemptAsync(Guid id, string sanitizedError, CancellationToken cancellationToken)
    {
        var batch = await GetAsync(id, cancellationToken);
        batch.FailAttempt(clock.UtcNow, sanitizedError);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CompleteAsync(
        Guid id,
        int totalRows,
        int validRows,
        int needsReviewRows,
        int duplicateRows,
        int conflictRows,
        DateOnly? statementStartDate,
        DateOnly? statementEndDate,
        ReconciliationStatus reconciliationStatus,
        string outcome,
        CancellationToken cancellationToken)
    {
        var batch = await GetAsync(id, cancellationToken);
        batch.Complete(
            clock.UtcNow,
            totalRows,
            validRows,
            needsReviewRows,
            duplicateRows,
            conflictRows,
            statementStartDate,
            statementEndDate,
            reconciliationStatus,
            outcome);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RetryAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await GetAsync(id, cancellationToken);
        batch.QueueRetry();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await GetAsync(id, cancellationToken);
        batch.EnsureCanDelete();

        // Retain the durable batch whenever file cleanup fails so the orphan remains visible and cleanup can be retried safely.
        await files.DeleteAsync(batch.StorageReference, cancellationToken);
        batches.Remove(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
