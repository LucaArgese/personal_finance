using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Imports;

public sealed class QueueImportService(
    IBankAccountRepository accounts,
    IImportFileStore files,
    IImportBatchRepository batches,
    IImportJobOutbox outbox,
    IIdentifierGenerator identifiers,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task<Guid> QueueAsync(Guid accountId, string originalFilename, Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var account = await accounts.GetAsync(accountId, cancellationToken)
            ?? throw new ApplicationRuleException(ApplicationErrorCode.NotFound, $"Bank account '{accountId}' was not found.");
        validateCsv(originalFilename, content);

        var storageReference = await files.SaveAsync(content, cancellationToken);
        try
        {
            var batch = ImportBatch.Queue(
                identifiers.NewId(), account.Id, account.Bank, originalFilename, storageReference, clock.UtcNow);
            await batches.AddAsync(batch, cancellationToken);
            await outbox.AddImportJobAsync(batch.Id, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return batch.Id;
        }
        catch (Exception persistenceFailure)
        {
            try
            {
                await files.DeleteAsync(storageReference, cancellationToken);
            }
            catch (Exception cleanupFailure)
            {
                throw new AggregateException("Import submission failed and its uploaded file could not be cleaned up.", persistenceFailure, cleanupFailure);
            }

            throw;
        }
    }

    private static void validateCsv(string originalFilename, Stream content)
    {
        if (string.IsNullOrWhiteSpace(originalFilename)
            || !string.Equals(Path.GetExtension(originalFilename.Trim()), ".csv", StringComparison.OrdinalIgnoreCase)
            || !content.CanRead
            || (content.CanSeek && content.Length == 0))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "A non-empty readable CSV file is required.");
        }
    }
}
