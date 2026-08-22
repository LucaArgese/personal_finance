namespace PersonalFinance.Domain.Cashflow;

public sealed class Category
{
    public static readonly Guid NotCategorizedId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private Category(Guid id, string name, Guid? parentId, bool isSystem)
    {
        if (id == Guid.Empty)
        {
            throw new DomainRuleException("Category ID cannot be empty.");
        }

        Id = id;
        Name = normalizeName(name);
        NormalizedName = Name.ToUpperInvariant();
        ParentId = parentId;
        IsSystem = isSystem;
        IsActive = true;
    }

    private Category()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public string NormalizedName { get; private set; }

    public Guid? ParentId { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsSystem { get; private set; }

    public static Category Create(Guid id, string name, Guid? parentId = null) => new(id, name, parentId, false);

    public static Category CreateNotCategorized() => new(NotCategorizedId, "Not Categorized", null, true);

    public void Rename(string name)
    {
        ensureMutable();
        Name = normalizeName(name);
        NormalizedName = Name.ToUpperInvariant();
    }

    public void MoveTo(Guid? parentId, bool parentHasParent)
    {
        ensureMutable();
        if (parentId == Id)
        {
            throw new DomainRuleException("A category cannot be its own parent.");
        }

        if (parentId.HasValue && parentHasParent)
        {
            throw new DomainRuleException("Category hierarchy supports only a parent and one child level.");
        }

        ParentId = parentId;
    }

    public void Deactivate(bool hasTransactions)
    {
        ensureMutable();
        ensureUnreferenced(hasTransactions);
        IsActive = false;
    }

    public void Activate()
    {
        ensureMutable();
        IsActive = true;
    }

    public void EnsureCanDelete(bool hasTransactions)
    {
        ensureMutable();
        ensureUnreferenced(hasTransactions);
    }

    private void ensureMutable()
    {
        if (IsSystem)
        {
            throw new DomainRuleException("The system category cannot be modified or deleted.");
        }
    }

    private static void ensureUnreferenced(bool hasTransactions)
    {
        if (hasTransactions)
        {
            throw new DomainRuleException("A category assigned to transactions cannot be deactivated or deleted.");
        }
    }

    private static string normalizeName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var normalized = name.Trim();
        if (normalized.Length is < 1 or > 100)
        {
            throw new DomainRuleException("Category name must contain between 1 and 100 characters.");
        }

        return normalized;
    }
}
