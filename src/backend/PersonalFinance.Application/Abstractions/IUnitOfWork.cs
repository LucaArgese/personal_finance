namespace PersonalFinance.Application.Abstractions;

/// <summary>Commits one application operation atomically across participating repositories and outbox records.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
