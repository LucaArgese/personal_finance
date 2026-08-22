using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class ImportBatchRepository(CashflowDbContext context) : IImportBatchRepository
{
    public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken) => context.ImportBatches.AddAsync(batch, cancellationToken).AsTask();

    public Task<ImportBatch?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        context.ImportBatches.Include("attempts").SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = context.ImportBatches.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(item => item.QueuedAtUtc).ThenBy(item => item.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<ImportBatch>(items, page, pageSize, total);
    }

    public Task AddCheckpointAsync(BalanceCheckpoint checkpoint, CancellationToken cancellationToken) => context.BalanceCheckpoints.AddAsync(checkpoint, cancellationToken).AsTask();
    public void Remove(ImportBatch batch) => context.ImportBatches.Remove(batch);
}
