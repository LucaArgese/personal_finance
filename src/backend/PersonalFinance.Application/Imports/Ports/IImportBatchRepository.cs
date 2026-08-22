using PersonalFinance.Domain.Imports;
using PersonalFinance.Application.Cashflow;

namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Persists import batches, attempts, checkpoints, and their durable processing state.</summary>
public interface IImportBatchRepository
{
    Task AddAsync(ImportBatch batch, CancellationToken cancellationToken);
    Task<ImportBatch?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task AddCheckpointAsync(BalanceCheckpoint checkpoint, CancellationToken cancellationToken);
    void Remove(ImportBatch batch);
}
