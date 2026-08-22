using PersonalFinance.Application.Abstractions;

namespace PersonalFinance.Infrastructure;

public sealed class GuidIdentifierGenerator : IIdentifierGenerator
{
    public Guid NewId() => Guid.NewGuid();
}
