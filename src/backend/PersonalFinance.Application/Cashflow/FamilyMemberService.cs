using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed class FamilyMemberService(
    IFamilyMemberRepository members,
    IIdentifierGenerator identifiers,
    IUnitOfWork unitOfWork)
{
    public async Task<FamilyMember> CreateAsync(string displayName, CancellationToken cancellationToken)
    {
        var member = FamilyMember.Create(identifiers.NewId(), displayName);
        await members.AddAsync(member, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return member;
    }

    public async Task<FamilyMember> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await members.GetAsync(id, cancellationToken) ?? throw notFound(id);

    public Task<IReadOnlyList<FamilyMember>> ListAsync(CancellationToken cancellationToken) => members.ListAsync(cancellationToken);

    public async Task<FamilyMember> UpdateAsync(Guid id, string displayName, CancellationToken cancellationToken)
    {
        var member = await GetAsync(id, cancellationToken);
        member.Rename(displayName);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return member;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var member = await GetAsync(id, cancellationToken);
        member.EnsureCanDelete(await members.OwnsAccountsAsync(id, cancellationToken));
        members.Remove(member);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static ApplicationRuleException notFound(Guid id) =>
        new(ApplicationErrorCode.NotFound, $"Family member '{id}' was not found.");
}
