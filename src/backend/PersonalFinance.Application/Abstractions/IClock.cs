namespace PersonalFinance.Application.Abstractions;

/// <summary>Supplies the current UTC time so durable workflow timestamps are deterministic and testable.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
