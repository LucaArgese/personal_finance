using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Persists the two-level category hierarchy and evaluates category references and naming conflicts.</summary>
public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken cancellationToken);
    Task<Category?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string normalizedName, Guid? parentId, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> HasChildrenAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken);
    void Remove(Category category);
}
