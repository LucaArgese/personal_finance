using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class CategoryRepository(CashflowDbContext context) : ICategoryRepository
{
    public Task AddAsync(Category category, CancellationToken cancellationToken) => context.Categories.AddAsync(category, cancellationToken).AsTask();
    public Task<Category?> GetAsync(Guid id, CancellationToken cancellationToken) => context.Categories.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) => await context.Categories.OrderBy(item => item.ParentId).ThenBy(item => item.Name).ThenBy(item => item.Id).ToListAsync(cancellationToken);
    public Task<bool> NameExistsAsync(string normalizedName, Guid? parentId, Guid? excludingId, CancellationToken cancellationToken) => context.Categories.AnyAsync(item => item.NormalizedName == normalizedName && item.ParentId == parentId && item.Id != excludingId, cancellationToken);
    public Task<bool> HasChildrenAsync(Guid id, CancellationToken cancellationToken) => context.Categories.AnyAsync(item => item.ParentId == id, cancellationToken);
    public Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => context.Transactions.AnyAsync(item => item.CategoryId == id, cancellationToken);
    public void Remove(Category category) => context.Categories.Remove(category);
}
