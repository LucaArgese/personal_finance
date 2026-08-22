using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Persists transactions and exposes bounded, filterable queries and duplicate checks.</summary>
public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);
    Task<Transaction?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken);
    Task<Transaction?> FindByBankTransactionIdAsync(Guid accountId, string bankTransactionId, CancellationToken cancellationToken);
    Task<bool> FingerprintExistsAsync(Guid accountId, string fingerprint, int version, CancellationToken cancellationToken);
    Task<IReadOnlyList<Transaction>> FindTransferCandidatesAsync(Transaction transaction, CancellationToken cancellationToken);
    byte[] GetConcurrencyToken(Transaction transaction);
    void SetExpectedConcurrencyToken(Transaction transaction, byte[] expectedToken);
}
