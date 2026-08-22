namespace PersonalFinance.Application.Abstractions;

/// <summary>Generates non-empty stable identifiers before persistence and asynchronous submission.</summary>
public interface IIdentifierGenerator
{
    Guid NewId();
}
