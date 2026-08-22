using Hangfire;
using PersonalFinance.Application.Imports.Ports;

namespace PersonalFinance.Engine.Imports;

public sealed class ImportOutboxDispatchJob(IImportOutboxDispatcher dispatcher)
{
    [Queue("imports")]
    [AutomaticRetry(Attempts = 0)]
    public Task<int> ExecuteAsync() => dispatcher.DispatchAsync(50, CancellationToken.None);
}
