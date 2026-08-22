using PersonalFinance.Application.Abstractions;

namespace PersonalFinance.Application.Tests.Cashflow;

internal sealed class SequentialIdentifierGenerator : IIdentifierGenerator
{
    private int value;

    public Guid NewId()
    {
        value++;
        return new Guid(value, 0, 0, new byte[8]);
    }
}
