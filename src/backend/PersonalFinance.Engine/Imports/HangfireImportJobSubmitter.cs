using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using PersonalFinance.Application.Imports.Ports;

namespace PersonalFinance.Engine.Imports;

public sealed class HangfireImportJobSubmitter(IBackgroundJobClient jobs) : IImportJobSubmitter
{
    public Task<string> SubmitAsync(Guid batchId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = jobs.Create(Job.FromExpression<ImportJob>(job => job.ExecuteAsync(batchId)), new EnqueuedState("imports"));
        return Task.FromResult(id);
    }
}
