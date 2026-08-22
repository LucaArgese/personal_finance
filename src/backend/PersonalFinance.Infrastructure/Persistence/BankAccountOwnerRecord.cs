namespace PersonalFinance.Infrastructure.Persistence;

public sealed class BankAccountOwnerRecord
{
    public Guid AccountId { get; set; }
    public Guid MemberId { get; set; }
}
