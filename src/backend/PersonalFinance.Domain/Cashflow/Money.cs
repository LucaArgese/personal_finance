namespace PersonalFinance.Domain.Cashflow;

public readonly record struct Money
{
    public Money(decimal amount)
    {
        if (amount < 0)
        {
            throw new DomainRuleException("Money must be an absolute, non-negative amount.");
        }

        Amount = decimal.Round(amount, 4, MidpointRounding.ToEven);
    }

    public decimal Amount { get; }
}
