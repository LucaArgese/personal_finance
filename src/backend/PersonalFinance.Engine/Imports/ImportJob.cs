using Hangfire;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Engine.Imports;

public sealed class ImportJob(ImportBatchService batches, ProcessImportService processor)
{
    [Queue("imports")]
    [AutomaticRetry(Attempts = 2, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task ExecuteAsync(Guid batchId)
    {
        var batch = await batches.GetAsync(batchId, CancellationToken.None);
        if (batch.Status == ImportBatchStatus.Failed)
        {
            await batches.RetryAsync(batchId, CancellationToken.None);
        }
        await processor.ProcessAsync(batchId, CancellationToken.None);
    }
}
