namespace PersonalFinance.Domain.Cashflow;

public sealed class DomainRuleException : InvalidOperationException
{
    public DomainRuleException()
    {
    }

    public DomainRuleException(string message)
        : base(message)
    {
    }

    public DomainRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
