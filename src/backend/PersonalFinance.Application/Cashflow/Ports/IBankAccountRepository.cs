using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Persists bank accounts and evaluates ownership and financial-history constraints.</summary>
public interface IBankAccountRepository
{
    Task AddAsync(BankAccount account, CancellationToken cancellationToken);
    Task<BankAccount?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<BankAccount>> ListAsync(CancellationToken cancellationToken);
    Task<bool> ExistsAsync(BankProvider bank, Iban iban, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasImportHistoryAsync(Guid id, CancellationToken cancellationToken);
    void Remove(BankAccount account);
}
