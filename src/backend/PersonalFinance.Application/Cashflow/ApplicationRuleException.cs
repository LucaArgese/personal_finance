using System.Diagnostics.CodeAnalysis;

namespace PersonalFinance.Application.Cashflow;

[SuppressMessage("Design", "CA1032:Implement standard exception constructors", Justification = "Every application exception requires a stable error code as part of its transport contract.")]
public sealed class ApplicationRuleException : InvalidOperationException
{
    public ApplicationRuleException(ApplicationErrorCode code, string message)
        : base(message)
    {
        Code = code;
    }

    public ApplicationErrorCode Code { get; }
}
