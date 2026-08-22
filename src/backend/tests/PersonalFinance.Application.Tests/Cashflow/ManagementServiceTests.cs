using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class ManagementServiceTests
{
    [TestMethod]
    public async Task MemberCrudSupportsCreateGetListUpdateAndDelete()
    {
        // Scenario: an unreferenced member moves through the complete CRUD lifecycle; normalized names persist and deletion removes the record.
        var store = new InMemoryCashflowStore();
        var service = new FamilyMemberService(store, new SequentialIdentifierGenerator(), store);

        var member = await service.CreateAsync("  Luca  ", CancellationToken.None);
        var fetched = await service.GetAsync(member.Id, CancellationToken.None);
        var listed = await service.ListAsync(CancellationToken.None);
        Assert.HasCount(1, listed);
        await service.UpdateAsync(member.Id, "Luca A.", CancellationToken.None);
        await service.DeleteAsync(member.Id, CancellationToken.None);

        Assert.AreSame(member, fetched);
        Assert.AreEqual("Luca A.", member.DisplayName);
        Assert.IsEmpty(store.Members);
        Assert.AreEqual(3, store.SaveCount);
    }

    [TestMethod]
    public async Task MemberServiceReportsValidationAndNotFoundOutcomes()
    {
        // Scenario: blank input and an unknown identity are rejected; invalid data is never persisted and absence maps to a not-found application outcome.
        var store = new InMemoryCashflowStore();
        var service = new FamilyMemberService(store, new SequentialIdentifierGenerator(), store);

        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.CreateAsync("   ", CancellationToken.None));
        var exception = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.GetAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.NotFound, exception.Code);
        Assert.IsEmpty(store.Members);
    }

    [TestMethod]
    public async Task MemberCrudPersistsAndProtectsAccountOwners()
    {
        // Scenario: a member is created and becomes an account owner; updates persist but deletion is blocked while ownership remains.
        var store = new InMemoryCashflowStore();
        var ids = new SequentialIdentifierGenerator();
        var members = new FamilyMemberService(store, ids, store);
        var member = await members.CreateAsync("Luca", CancellationToken.None);
        store.Accounts.Add(BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [member.Id]));

        await members.UpdateAsync(member.Id, "Luca A.", CancellationToken.None);

        Assert.AreEqual("Luca A.", member.DisplayName);
        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => members.DeleteAsync(member.Id, CancellationToken.None));
    }

    [TestMethod]
    public async Task AccountCreationValidatesOwnersAndUniqueBankIban()
    {
        // Scenario: a valid member owns a new bank account; another account with the same bank and IBAN is rejected as a conflict.
        var store = new InMemoryCashflowStore();
        var ids = new SequentialIdentifierGenerator();
        var member = FamilyMember.Create(Guid.NewGuid(), "Owner");
        store.Members.Add(member);
        var accounts = new BankAccountService(store, store, ids, store);

        await accounts.CreateAsync(BankProvider.AbnAmro, "NL91ABNA0417164300", Currency.Eur, [member.Id], CancellationToken.None);
        var exception = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            accounts.CreateAsync(BankProvider.AbnAmro, "NL91ABNA0417164300", Currency.Eur, [member.Id], CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.Conflict, exception.Code);
    }

    [TestMethod]
    public async Task AccountCrudSupportsJointOwnershipAndNormalizedIdentity()
    {
        // Scenario: two existing members jointly own an account; retrieval and listing preserve both owners and normalize the supplied IBAN.
        var store = new InMemoryCashflowStore();
        var firstOwner = FamilyMember.Create(Guid.NewGuid(), "First owner");
        var secondOwner = FamilyMember.Create(Guid.NewGuid(), "Second owner");
        store.Members.AddRange([firstOwner, secondOwner]);
        var service = new BankAccountService(store, store, new SequentialIdentifierGenerator(), store);

        var account = await service.CreateAsync(BankProvider.AbnAmro, "nl91 abna 0417 1643 00", Currency.Eur, [firstOwner.Id, secondOwner.Id], CancellationToken.None);
        var fetched = await service.GetAsync(account.Id, CancellationToken.None);
        var listed = await service.ListAsync(CancellationToken.None);

        Assert.AreSame(account, fetched);
        Assert.HasCount(1, listed);
        Assert.AreEqual("NL91ABNA0417164300", account.Iban.Value);
        CollectionAssert.AreEquivalent(new[] { firstOwner.Id, secondOwner.Id }, account.OwnerIds.ToArray());
    }

    [TestMethod]
    public async Task AccountServiceRejectsUnknownOwnersAndMissingAccounts()
    {
        // Scenario: account creation references an unknown member and retrieval references an unknown account; validation and not-found outcomes remain distinct.
        var store = new InMemoryCashflowStore();
        var service = new BankAccountService(store, store, new SequentialIdentifierGenerator(), store);

        var validation = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.CreateAsync(BankProvider.Bunq, "NL91ABNA0417164300", Currency.Eur, [Guid.NewGuid()], CancellationToken.None));
        var notFound = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.GetAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.Validation, validation.Code);
        Assert.AreEqual(ApplicationErrorCode.NotFound, notFound.Code);
    }

    [TestMethod]
    public async Task AccountUpdateCanReplaceItsOnlyOwner()
    {
        // Scenario: a personal account changes from one existing family member to another; the update preserves the ownership invariant throughout.
        var store = new InMemoryCashflowStore();
        var firstOwner = FamilyMember.Create(Guid.NewGuid(), "First owner");
        var replacementOwner = FamilyMember.Create(Guid.NewGuid(), "Replacement owner");
        store.Members.AddRange([firstOwner, replacementOwner]);
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL91ABNA0417164300"), Currency.Eur, [firstOwner.Id]);
        store.Accounts.Add(account);
        var service = new BankAccountService(store, store, new SequentialIdentifierGenerator(), store);

        await service.UpdateAsync(account.Id, account.Bank, account.Iban.Value, account.BalanceCurrency, [replacementOwner.Id], CancellationToken.None);

        CollectionAssert.AreEquivalent(new[] { replacementOwner.Id }, account.OwnerIds.ToArray());
    }

    [TestMethod]
    public async Task AccountDeletionRejectsFinancialHistory()
    {
        // Scenario: an account has an imported transaction; deletion is rejected so its financial provenance cannot be orphaned.
        var store = new InMemoryCashflowStore();
        var owner = FamilyMember.Create(Guid.NewGuid(), "Owner");
        store.Members.Add(owner);
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.Revolut, new Iban("NL91ABNA0417164300"), Currency.Eur, [owner.Id]);
        store.Accounts.Add(account);
        store.Transactions.Add(Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 1,
            new TransactionDetails(account.Id, new DateOnly(2026, 8, 14), new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense),
            Currency.Eur, null, new string('A', 64), 1, null));
        var service = new BankAccountService(store, store, new SequentialIdentifierGenerator(), store);

        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.DeleteAsync(account.Id, CancellationToken.None));
    }

    [TestMethod]
    public async Task CategoryServiceRejectsThirdLevelAndSiblingNameCollision()
    {
        // Scenario: categories support only parent and child; a grandchild and duplicate sibling name are both rejected before persistence.
        var store = new InMemoryCashflowStore();
        var service = new CategoryService(store, new SequentialIdentifierGenerator(), store);
        var parent = await service.CreateAsync("Housing", null, CancellationToken.None);
        var child = await service.CreateAsync("Utilities", parent.Id, CancellationToken.None);

        await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.CreateAsync("Electricity", child.Id, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.CreateAsync(" utilities ", parent.Id, CancellationToken.None));
    }

    [TestMethod]
    public async Task CategoryServiceProtectsSystemAndReferencedCategories()
    {
        // Scenario: the protected system category and a user category assigned to a transaction cannot be deactivated or deleted.
        var store = new InMemoryCashflowStore();
        var service = new CategoryService(store, new SequentialIdentifierGenerator(), store);
        var category = await service.CreateAsync("Food", null, CancellationToken.None);
        store.Transactions.Add(Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 1,
            new TransactionDetails(Guid.NewGuid(), new DateOnly(2026, 8, 14), new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, CategoryId: category.Id),
            Currency.Eur, null, new string('B', 64), 1, null));

        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.SetActiveAsync(Category.NotCategorizedId, false, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.DeleteAsync(category.Id, CancellationToken.None));
    }

    [TestMethod]
    public async Task CategoryCrudSupportsHierarchyUpdateActivationAndDeletion()
    {
        // Scenario: a category is created beneath a parent, retrieved, moved to the root, deactivated, reactivated, and deleted when unreferenced.
        var store = new InMemoryCashflowStore();
        var service = new CategoryService(store, new SequentialIdentifierGenerator(), store);
        var parent = await service.CreateAsync("Housing", null, CancellationToken.None);
        var child = await service.CreateAsync("Utilities", parent.Id, CancellationToken.None);

        Assert.AreSame(child, await service.GetAsync(child.Id, CancellationToken.None));
        Assert.HasCount(3, await service.ListAsync(CancellationToken.None));
        await service.UpdateAsync(child.Id, "Household utilities", null, CancellationToken.None);
        await service.SetActiveAsync(child.Id, false, CancellationToken.None);
        Assert.IsFalse(child.IsActive);
        await service.SetActiveAsync(child.Id, true, CancellationToken.None);
        await service.DeleteAsync(child.Id, CancellationToken.None);

        Assert.IsTrue(child.IsActive);
        Assert.IsFalse(store.Categories.Contains(child));
    }

    [TestMethod]
    public async Task CategoryServiceRejectsCyclesMissingParentsAndParentDeletion()
    {
        // Scenario: hierarchy changes attempt a cycle, reference an unknown parent, and delete a parent with children; each unsafe operation is rejected.
        var store = new InMemoryCashflowStore();
        var service = new CategoryService(store, new SequentialIdentifierGenerator(), store);
        var parent = await service.CreateAsync("Housing", null, CancellationToken.None);
        var child = await service.CreateAsync("Utilities", parent.Id, CancellationToken.None);

        var cycle = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.UpdateAsync(parent.Id, parent.Name, child.Id, CancellationToken.None));
        var missing = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.CreateAsync("Transport", Guid.NewGuid(), CancellationToken.None));
        var referenced = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.DeleteAsync(parent.Id, CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.Validation, cycle.Code);
        Assert.AreEqual(ApplicationErrorCode.NotFound, missing.Code);
        Assert.AreEqual(ApplicationErrorCode.Conflict, referenced.Code);
    }
}
