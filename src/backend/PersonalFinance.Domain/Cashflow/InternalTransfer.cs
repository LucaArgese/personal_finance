namespace PersonalFinance.Domain.Cashflow;

public sealed class InternalTransfer
{
    private InternalTransfer(Guid id, Transaction outgoing, Transaction incoming)
    {
        if (id == Guid.Empty)
        {
            throw new DomainRuleException("Internal transfer ID cannot be empty.");
        }

        if (outgoing.Id == incoming.Id || outgoing.AccountId == incoming.AccountId)
        {
            throw new DomainRuleException("An internal transfer must connect two transactions on different accounts.");
        }

        if (outgoing.Status != TransactionStatus.Valid || incoming.Status != TransactionStatus.Valid)
        {
            throw new DomainRuleException("Only valid transactions can be paired as a transfer.");
        }

        if (outgoing.Direction != TransactionDirection.Outgoing || incoming.Direction != TransactionDirection.Incoming)
        {
            throw new DomainRuleException("An internal transfer requires one outgoing and one incoming transaction.");
        }

        Id = id;
        OutgoingTransactionId = outgoing.Id;
        IncomingTransactionId = incoming.Id;
        PreviousOutgoingType = outgoing.Type!.Value;
        PreviousIncomingType = incoming.Type!.Value;
        outgoing.AttachTransfer(id);
        incoming.AttachTransfer(id);
    }

    private InternalTransfer()
    {
    }

    public Guid Id { get; private set; }

    public Guid OutgoingTransactionId { get; private set; }

    public Guid IncomingTransactionId { get; private set; }

    public TransactionType PreviousOutgoingType { get; private set; }

    public TransactionType PreviousIncomingType { get; private set; }

    public static InternalTransfer Pair(Guid id, Transaction outgoing, Transaction incoming)
    {
        ArgumentNullException.ThrowIfNull(outgoing);
        ArgumentNullException.ThrowIfNull(incoming);
        return new InternalTransfer(id, outgoing, incoming);
    }

    public void Unlink(Transaction outgoing, Transaction incoming)
    {
        ArgumentNullException.ThrowIfNull(outgoing);
        ArgumentNullException.ThrowIfNull(incoming);
        if (outgoing.Id != OutgoingTransactionId || incoming.Id != IncomingTransactionId)
        {
            throw new DomainRuleException("The supplied transactions do not belong to this transfer.");
        }

        outgoing.DetachTransfer(normalizePreviousType(PreviousOutgoingType, TransactionType.Expense));
        incoming.DetachTransfer(normalizePreviousType(PreviousIncomingType, TransactionType.Income));
    }

    private static TransactionType normalizePreviousType(TransactionType previous, TransactionType fallback) =>
        previous == TransactionType.Transfer ? fallback : previous;
}
