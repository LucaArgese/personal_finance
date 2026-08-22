using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Tests.Cashflow;

[TestClass]
public sealed class AccountAndMemberTests
{
    [TestMethod]
    public void JointAccountRequiresUniqueExplicitOwners()
    {
        // Scenario: two different family members jointly own one account; both identities are retained and a duplicate ownership entry is rejected.
        var firstOwner = Guid.NewGuid();
        var secondOwner = Guid.NewGuid();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [firstOwner, secondOwner]);

        Assert.HasCount(2, account.OwnerIds);
        Assert.ThrowsExactly<DomainRuleException>(() => account.AddOwner(firstOwner));
    }

    [TestMethod]
    public void AccountCannotLoseItsLastOwner()
    {
        // Scenario: a personally owned account would become ownerless; removing its sole owner is blocked to preserve explicit ownership.
        var ownerId = Guid.NewGuid();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [ownerId]);

        Assert.ThrowsExactly<DomainRuleException>(() => account.RemoveOwner(ownerId));
    }

    [TestMethod]
    public void AccountWithFinancialHistoryCannotBeDeletedOrChangeCurrency()
    {
        // Scenario: an account already has imported movements; destructive deletion and balance-currency reinterpretation are both rejected.
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [Guid.NewGuid()]);

        Assert.ThrowsExactly<DomainRuleException>(() => account.EnsureCanDelete(true, false));
        Assert.ThrowsExactly<DomainRuleException>(() => account.ChangeBalanceCurrency(Currency.Usd, true));
    }

    [TestMethod]
    public void MemberWithAccountOwnershipCannotBeDeleted()
    {
        // Scenario: a family member remains attached to an account; deletion is rejected until ownership is moved or removed.
        var member = FamilyMember.Create(Guid.NewGuid(), " Luca ");

        Assert.AreEqual("Luca", member.DisplayName);
        Assert.ThrowsExactly<DomainRuleException>(() => member.EnsureCanDelete(true));
    }

    [TestMethod]
    public void AccountRejectsUnsupportedBankProviderValues()
    {
        // Scenario: a non-HTTP caller supplies an undefined enum value; account creation rejects it so only the three supported providers reach imports or persistence.
        var unsupported = (BankProvider)999;

        Assert.ThrowsExactly<DomainRuleException>(() =>
            BankAccount.Create(Guid.NewGuid(), unsupported, new Iban("NL91ABNA0417164300"), Currency.Eur, [Guid.NewGuid()]));
    }
}
