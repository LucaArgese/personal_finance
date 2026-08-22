using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Imports;

public sealed class ImportBatch
{
    private readonly List<ImportAttempt> attempts = [];

    private ImportBatch(Guid id, Guid accountId, BankProvider bank, string originalFilename, string storageReference, DateTimeOffset queuedAtUtc)
    {
        if (id == Guid.Empty || accountId == Guid.Empty)
        {
            throw new DomainRuleException("Import batch and account IDs cannot be empty.");
        }

        Id = id;
        AccountId = accountId;
        Bank = bank;
        OriginalFilename = requireText(originalFilename, "Original filename");
        StorageReference = requireText(storageReference, "Storage reference");
        QueuedAtUtc = queuedAtUtc.ToUniversalTime();
        Status = ImportBatchStatus.Queued;
        ReconciliationStatus = ReconciliationStatus.Unavailable;
    }

    private ImportBatch()
    {
        OriginalFilename = string.Empty;
        StorageReference = string.Empty;
    }

    public Guid Id { get; private set; }

    public Guid AccountId { get; private set; }

    public BankProvider Bank { get; private set; }

    public string OriginalFilename { get; private set; }

    public string StorageReference { get; private set; }

    public DateTimeOffset QueuedAtUtc { get; private set; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public ImportBatchStatus Status { get; private set; }

    public int TotalRows { get; private set; }

    public int ValidRows { get; private set; }

    public int NeedsReviewRows { get; private set; }

    public int DuplicateRows { get; private set; }

    public int ConflictRows { get; private set; }

    public DateOnly? StatementStartDate { get; private set; }

    public DateOnly? StatementEndDate { get; private set; }

    public ReconciliationStatus ReconciliationStatus { get; private set; }

    public string? Outcome { get; private set; }

    public IReadOnlyList<ImportAttempt> Attempts => attempts;

    public static ImportBatch Queue(Guid id, Guid accountId, BankProvider bank, string originalFilename, string storageReference, DateTimeOffset queuedAtUtc) =>
        new(id, accountId, bank, originalFilename, storageReference, queuedAtUtc);

    public ImportAttempt StartAttempt(Guid attemptId, DateTimeOffset startedAtUtc)
    {
        if (Status is ImportBatchStatus.Completed or ImportBatchStatus.Processing)
        {
            throw new DomainRuleException("Only queued or failed imports can start processing.");
        }

        if (attempts.Count >= 3)
        {
            throw new DomainRuleException("An import cannot exceed three total processing attempts.");
        }

        var attempt = ImportAttempt.Start(attemptId, Id, attempts.Count + 1, startedAtUtc);
        attempts.Add(attempt);
        Status = ImportBatchStatus.Processing;
        StartedAtUtc ??= startedAtUtc.ToUniversalTime();
        return attempt;
    }

    public void Complete(
        DateTimeOffset completedAtUtc,
        int totalRows,
        int validRows,
        int needsReviewRows,
        int duplicateRows,
        int conflictRows,
        DateOnly? statementStartDate,
        DateOnly? statementEndDate,
        ReconciliationStatus reconciliationStatus,
        string outcome)
    {
        var attempt = currentAttempt();
        validateCounts(totalRows, validRows, needsReviewRows, duplicateRows, conflictRows);
        attempt.Succeed(completedAtUtc);
        TotalRows = totalRows;
        ValidRows = validRows;
        NeedsReviewRows = needsReviewRows;
        DuplicateRows = duplicateRows;
        ConflictRows = conflictRows;
        StatementStartDate = statementStartDate;
        StatementEndDate = statementEndDate;
        ReconciliationStatus = reconciliationStatus;
        Outcome = requireText(outcome, "Outcome");
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        Status = ImportBatchStatus.Completed;
    }

    public void MarkFileDeleted()
    {
        if (Status != ImportBatchStatus.Completed)
        {
            throw new DomainRuleException("Only a completed import can clear its storage reference.");
        }

        StorageReference = string.Empty;
    }

    public void FailAttempt(DateTimeOffset endedAtUtc, string sanitizedError)
    {
        var attempt = currentAttempt();
        attempt.Fail(endedAtUtc, sanitizedError);
        Status = ImportBatchStatus.Failed;
        CompletedAtUtc = endedAtUtc.ToUniversalTime();
        Outcome = "Import processing failed.";
    }

    public void QueueRetry()
    {
        if (Status != ImportBatchStatus.Failed || attempts.Count >= 3)
        {
            throw new DomainRuleException("Only a failed import with remaining attempts can be retried.");
        }

        Status = ImportBatchStatus.Queued;
        CompletedAtUtc = null;
    }

    public void EnsureCanDelete()
    {
        if (Status != ImportBatchStatus.Failed)
        {
            throw new DomainRuleException("Only failed import batches can be deleted.");
        }
    }

    private ImportAttempt currentAttempt()
    {
        if (Status != ImportBatchStatus.Processing || attempts.Count == 0)
        {
            throw new DomainRuleException("The import batch is not processing.");
        }

        return attempts[^1];
    }

    private static void validateCounts(int total, params int[] counts)
    {
        if (total < 0 || counts.Any(count => count < 0) || counts.Sum() != total)
        {
            throw new DomainRuleException("Import row counts must be non-negative and add up to the total.");
        }
    }

    private static string requireText(string value, string field)
    {
        ArgumentNullException.ThrowIfNull(value);
        var normalized = value.Trim();
        if (normalized.Length == 0)
        {
            throw new DomainRuleException($"{field} is required.");
        }

        return normalized;
    }
}
