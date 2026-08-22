namespace PersonalFinance.Domain.Cashflow;

public sealed class DomainRuleException : InvalidOperationException
{
    public DomainRuleException(string message)
        : base(message)
    {
    }
}
