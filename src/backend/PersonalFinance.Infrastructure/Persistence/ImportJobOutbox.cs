using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Imports.Ports;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class ImportJobOutbox(CashflowDbContext context, IIdentifierGenerator identifiers, IClock clock) : IImportJobOutbox
{
    public Task AddImportJobAsync(Guid batchId, CancellationToken cancellationToken) =>
        context.ImportJobOutbox.AddAsync(new ImportJobOutboxRecord
        {
            Id = identifiers.NewId(),
            ImportBatchId = batchId,
            CreatedAtUtc = clock.UtcNow
        }, cancellationToken).AsTask();
}
