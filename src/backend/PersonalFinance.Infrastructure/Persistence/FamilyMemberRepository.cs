using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class FamilyMemberRepository(CashflowDbContext context) : IFamilyMemberRepository
{
    public Task AddAsync(FamilyMember member, CancellationToken cancellationToken) => context.FamilyMembers.AddAsync(member, cancellationToken).AsTask();
    public Task<FamilyMember?> GetAsync(Guid id, CancellationToken cancellationToken) => context.FamilyMembers.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    public async Task<IReadOnlyList<FamilyMember>> ListAsync(CancellationToken cancellationToken) => await context.FamilyMembers.OrderBy(item => item.DisplayName).ThenBy(item => item.Id).ToListAsync(cancellationToken);
    public Task<bool> OwnsAccountsAsync(Guid id, CancellationToken cancellationToken) => context.BankAccountOwners.AnyAsync(owner => owner.MemberId == id, cancellationToken);
    public void Remove(FamilyMember member) => context.FamilyMembers.Remove(member);
}
