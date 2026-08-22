namespace PersonalFinance.Infrastructure.Persistence;

public sealed class TransactionValidationErrorRecord
{
    public Guid TransactionId { get; set; }
    public int Sequence { get; set; }
    public string Message { get; set; } = string.Empty;
}
