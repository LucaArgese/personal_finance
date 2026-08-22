namespace PersonalFinance.Infrastructure.Persistence;

public sealed class ImportJobOutboxRecord
{
    public Guid Id { get; set; }
    public Guid ImportBatchId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? DispatchedAtUtc { get; set; }
    public int DispatchAttempts { get; set; }
    public string? LastError { get; set; }
}
