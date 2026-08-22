using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow;

public sealed class CategoryService(
    ICategoryRepository categories,
    IIdentifierGenerator identifiers,
    IUnitOfWork unitOfWork)
{
    public async Task<Category> CreateAsync(string name, Guid? parentId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        var normalized = normalize(name);
        if (await categories.NameExistsAsync(normalized, parentId, null, cancellationToken))
        {
            throw duplicateName();
        }

        if (parentId.HasValue)
        {
            var parent = await GetAsync(parentId.Value, cancellationToken);
            if (parent.ParentId.HasValue || !parent.IsActive)
            {
                throw new ApplicationRuleException(ApplicationErrorCode.Validation, "A child requires an active top-level parent.");
            }
        }

        var category = Category.Create(identifiers.NewId(), name, parentId);
        await categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return category;
    }

    public async Task<Category> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await categories.GetAsync(id, cancellationToken) ?? throw notFound(id);

    public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) => categories.ListAsync(cancellationToken);

    public async Task<Category> UpdateAsync(Guid id, string name, Guid? parentId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        var category = await GetAsync(id, cancellationToken);
        var normalized = normalize(name);
        if (await categories.NameExistsAsync(normalized, parentId, id, cancellationToken))
        {
            throw duplicateName();
        }

        Category? parent = null;
        if (parentId.HasValue)
        {
            parent = await GetAsync(parentId.Value, cancellationToken);
            if (parent.ParentId.HasValue || parent.ParentId == id)
            {
                throw new ApplicationRuleException(ApplicationErrorCode.Validation, "Category hierarchy cannot exceed two levels or contain a cycle.");
            }

            if (parent.Id != category.ParentId && await categories.HasChildrenAsync(id, cancellationToken))
            {
                throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "A category with children cannot become a child category.");
            }
        }

        category.Rename(name);
        category.MoveTo(parentId, parent?.ParentId.HasValue == true);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return category;
    }

    public async Task SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken)
    {
        var category = await GetAsync(id, cancellationToken);
        if (active)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate(await categories.HasTransactionsAsync(id, cancellationToken));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await GetAsync(id, cancellationToken);
        if (await categories.HasChildrenAsync(id, cancellationToken))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "A category with children cannot be deleted.");
        }

        category.EnsureCanDelete(await categories.HasTransactionsAsync(id, cancellationToken));
        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string normalize(string name) => name.Trim().ToUpperInvariant();

    private static ApplicationRuleException duplicateName() =>
        new(ApplicationErrorCode.Conflict, "A category with this name already exists at the selected hierarchy level.");

    private static ApplicationRuleException notFound(Guid id) =>
        new(ApplicationErrorCode.NotFound, $"Category '{id}' was not found.");
}
