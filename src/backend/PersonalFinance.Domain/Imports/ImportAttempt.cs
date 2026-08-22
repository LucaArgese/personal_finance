using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Imports;

public sealed class ImportAttempt
{
    private ImportAttempt(Guid id, Guid batchId, int attemptNumber, DateTimeOffset startedAtUtc)
    {
        if (id == Guid.Empty || batchId == Guid.Empty || attemptNumber is < 1 or > 3)
        {
            throw new DomainRuleException("Import attempt identity and number are invalid.");
        }

        Id = id;
        ImportBatchId = batchId;
        AttemptNumber = attemptNumber;
        StartedAtUtc = startedAtUtc.ToUniversalTime();
    }

    private ImportAttempt()
    {
    }

    public Guid Id { get; private set; }

    public Guid ImportBatchId { get; private set; }

    public int AttemptNumber { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? EndedAtUtc { get; private set; }

    public bool Succeeded { get; private set; }

    public string? ErrorSummary { get; private set; }

    internal static ImportAttempt Start(Guid id, Guid batchId, int attemptNumber, DateTimeOffset startedAtUtc) =>
        new(id, batchId, attemptNumber, startedAtUtc);

    internal void Succeed(DateTimeOffset endedAtUtc)
    {
        ensureOpen();
        EndedAtUtc = endedAtUtc.ToUniversalTime();
        Succeeded = true;
    }

    internal void Fail(DateTimeOffset endedAtUtc, string errorSummary)
    {
        ensureOpen();
        ArgumentException.ThrowIfNullOrWhiteSpace(errorSummary);
        EndedAtUtc = endedAtUtc.ToUniversalTime();
        ErrorSummary = errorSummary.Trim();
    }

    private void ensureOpen()
    {
        if (EndedAtUtc.HasValue)
        {
            throw new DomainRuleException("An import attempt has already ended.");
        }
    }
}
