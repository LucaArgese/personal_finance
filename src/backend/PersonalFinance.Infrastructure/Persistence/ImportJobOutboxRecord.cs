namespace PersonalFinance.Infrastructure.Persistence;

public sealed class ImportJobOutboxRecord
{
    public Guid Id { get; set; }
    public Guid ImportBatchId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? DispatchedAtUtc { get; set; }
    public int DispatchAttempts { get; set; }
    public string? LastError { get; set; }
    public Guid? ClaimToken { get; set; }
    public DateTimeOffset? ClaimedAtUtc { get; set; }
    public string? BackgroundJobId { get; set; }
}
