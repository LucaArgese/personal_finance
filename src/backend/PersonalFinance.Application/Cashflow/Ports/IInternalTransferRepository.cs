using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Persists internal-transfer pairs and supports idempotent transaction linkage.</summary>
public interface IInternalTransferRepository
{
    Task AddAsync(InternalTransfer transfer, CancellationToken cancellationToken);
    Task<InternalTransfer?> GetAsync(Guid id, CancellationToken cancellationToken);
    void Remove(InternalTransfer transfer);
}
