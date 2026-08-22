using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Imports.Ports;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class ImportOutboxDispatcher(
    CashflowDbContext context,
    IImportJobSubmitter jobs,
    IIdentifierGenerator identifiers,
    IClock clock) : IImportOutboxDispatcher
{
    private static readonly TimeSpan ClaimTimeout = TimeSpan.FromMinutes(5);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The durable dispatcher must release its claim and persist a sanitized failure for every submission failure so later polling can retry it.")]
    public async Task<int> DispatchAsync(int maximumCount, CancellationToken cancellationToken)
    {
        if (maximumCount is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(maximumCount));
        var completed = 0;
        for (var index = 0; index < maximumCount; index++)
        {
            var record = await claimNext(cancellationToken);
            if (record is null) break;
            try
            {
                var jobId = await jobs.SubmitAsync(record.ImportBatchId, cancellationToken);
                record.BackgroundJobId = jobId;
                record.DispatchedAtUtc = clock.UtcNow;
                record.ClaimToken = null;
                record.ClaimedAtUtc = null;
                record.LastError = null;
                await context.SaveChangesAsync(cancellationToken);
                completed++;
            }
            catch (Exception exception)
            {
                record.ClaimToken = null;
                record.ClaimedAtUtc = null;
                record.LastError = sanitize(exception.Message);
                await context.SaveChangesAsync(cancellationToken);
            }
        }
        return completed;
    }

    /// <summary>Atomically claims one undispatched row; expired claims recover work abandoned by a crashed dispatcher.</summary>
    private async Task<ImportJobOutboxRecord?> claimNext(CancellationToken cancellationToken)
    {
        var token = identifiers.NewId();
        var now = clock.UtcNow;
        var expired = now - ClaimTimeout;
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE TOP (1) [imports].[ImportJobOutbox] WITH (UPDLOCK, READPAST, ROWLOCK)
            SET [ClaimToken] = {token}, [ClaimedAtUtc] = {now}, [DispatchAttempts] = [DispatchAttempts] + 1
            WHERE [DispatchedAtUtc] IS NULL AND ([ClaimedAtUtc] IS NULL OR [ClaimedAtUtc] < {expired})
            """, cancellationToken);
        context.ChangeTracker.Clear();
        return await context.ImportJobOutbox.SingleOrDefaultAsync(item => item.ClaimToken == token, cancellationToken);
    }

    private static string sanitize(string message)
    {
        var value = string.Join(' ', message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        return value.Length <= 500 ? value : value[..500];
    }
}
