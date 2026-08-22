using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Persists and queries family members without exposing a concrete data-access technology.</summary>
public interface IFamilyMemberRepository
{
    Task AddAsync(FamilyMember member, CancellationToken cancellationToken);
    Task<FamilyMember?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<FamilyMember>> ListAsync(CancellationToken cancellationToken);
    Task<bool> OwnsAccountsAsync(Guid id, CancellationToken cancellationToken);
    void Remove(FamilyMember member);
}
