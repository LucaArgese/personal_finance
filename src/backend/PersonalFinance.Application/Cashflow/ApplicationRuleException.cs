namespace PersonalFinance.Application.Cashflow;

public sealed class ApplicationRuleException : InvalidOperationException
{
    public ApplicationRuleException(ApplicationErrorCode code, string message)
        : base(message)
    {
        Code = code;
    }

    public ApplicationErrorCode Code { get; }
}
