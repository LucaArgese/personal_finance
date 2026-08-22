namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Claims and dispatches durable import-job intents, returning the number completed in this pass.</summary>
public interface IImportOutboxDispatcher
{
    Task<int> DispatchAsync(int maximumCount, CancellationToken cancellationToken);
}
