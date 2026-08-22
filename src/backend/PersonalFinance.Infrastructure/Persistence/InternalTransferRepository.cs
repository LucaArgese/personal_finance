using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class InternalTransferRepository(CashflowDbContext context) : IInternalTransferRepository
{
    public Task AddAsync(InternalTransfer transfer, CancellationToken cancellationToken) => context.InternalTransfers.AddAsync(transfer, cancellationToken).AsTask();
    public Task<InternalTransfer?> GetAsync(Guid id, CancellationToken cancellationToken) => context.InternalTransfers.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    public void Remove(InternalTransfer transfer) => context.InternalTransfers.Remove(transfer);
}
