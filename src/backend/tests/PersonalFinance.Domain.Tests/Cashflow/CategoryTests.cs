using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Tests.Cashflow;

[TestClass]
public sealed class CategoryTests
{
    [TestMethod]
    public void CategoryAllowsOnlyParentAndChildLevels()
    {
        // Scenario: a category is moved below an existing child; the third level is rejected while a direct parent assignment is valid.
        var category = Category.Create(Guid.NewGuid(), "Electricity");
        category.MoveTo(Guid.NewGuid(), false);

        Assert.IsNotNull(category.ParentId);
        Assert.ThrowsExactly<DomainRuleException>(() => category.MoveTo(Guid.NewGuid(), true));
    }

    [TestMethod]
    public void SystemCategoryCannotBeChanged()
    {
        // Scenario: the protected Not Categorized category is presented to a user; rename, deactivate, and delete operations remain unavailable.
        var category = Category.CreateNotCategorized();

        Assert.ThrowsExactly<DomainRuleException>(() => category.Rename("Unknown"));
        Assert.ThrowsExactly<DomainRuleException>(() => category.Deactivate(false));
        Assert.ThrowsExactly<DomainRuleException>(() => category.EnsureCanDelete(false));
    }

    [TestMethod]
    public void ReferencedCategoryCannotBeDeactivatedOrDeleted()
    {
        // Scenario: historical transactions use an ordinary category; it remains active and cannot be removed until references are handled outside V1.
        var category = Category.Create(Guid.NewGuid(), "Groceries");

        Assert.ThrowsExactly<DomainRuleException>(() => category.Deactivate(true));
        Assert.ThrowsExactly<DomainRuleException>(() => category.EnsureCanDelete(true));
        Assert.IsTrue(category.IsActive);
    }
}
