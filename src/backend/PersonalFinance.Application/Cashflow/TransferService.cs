using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed class TransferService(
    ITransactionRepository transactions,
    IInternalTransferRepository transfers,
    IIdentifierGenerator identifiers,
    IUnitOfWork unitOfWork) : ITransferDetector
{
    public async Task<InternalTransfer> PairAsync(Guid outgoingId, Guid incomingId, CancellationToken cancellationToken)
    {
        var outgoing = await requireTransaction(outgoingId, cancellationToken);
        var incoming = await requireTransaction(incomingId, cancellationToken);
        var transfer = InternalTransfer.Pair(identifiers.NewId(), outgoing, incoming);
        await transfers.AddAsync(transfer, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return transfer;
    }

    public async Task UnlinkAsync(Guid transferId, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetAsync(transferId, cancellationToken)
            ?? throw new ApplicationRuleException(ApplicationErrorCode.NotFound, $"Transfer '{transferId}' was not found.");
        var outgoing = await requireTransaction(transfer.OutgoingTransactionId, cancellationToken);
        var incoming = await requireTransaction(transfer.IncomingTransactionId, cancellationToken);
        transfer.Unlink(outgoing, incoming);
        transfers.Remove(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<InternalTransfer?> DetectAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await requireTransaction(transactionId, cancellationToken);
        if (transaction.InternalTransferId.HasValue || transaction.Status != TransactionStatus.Valid)
        {
            return null;
        }

        var candidates = await transactions.FindTransferCandidatesAsync(transaction, cancellationToken);
        if (candidates.Count != 1)
        {
            return null;
        }

        var counterpart = candidates[0];
        var outgoing = transaction.Direction == TransactionDirection.Outgoing ? transaction : counterpart;
        var incoming = transaction.Direction == TransactionDirection.Incoming ? transaction : counterpart;
        return await PairAsync(outgoing.Id, incoming.Id, cancellationToken);
    }

    private async Task<Transaction> requireTransaction(Guid id, CancellationToken cancellationToken) =>
        await transactions.GetAsync(id, cancellationToken)
        ?? throw new ApplicationRuleException(ApplicationErrorCode.NotFound, $"Transaction '{id}' was not found.");
}
