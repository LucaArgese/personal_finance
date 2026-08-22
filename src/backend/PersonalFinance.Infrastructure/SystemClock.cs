using PersonalFinance.Application.Abstractions;

namespace PersonalFinance.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
