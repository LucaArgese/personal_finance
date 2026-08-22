using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Tests.Cashflow;

[TestClass]
public sealed class TransferAndCalculationTests
{
    [TestMethod]
    public void CrossCurrencyTransferChangesBalancesButNotCashflowTotals()
    {
        // Scenario: EUR leaves one account and USD reaches another on the same date; pairing allows unequal amounts and excludes both sides from income and expense.
        var outgoing = createTransaction(Guid.NewGuid(), new Money(100), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);
        var incoming = createTransaction(Guid.NewGuid(), new Money(108), Currency.Usd, TransactionDirection.Incoming, TransactionType.Income);

        InternalTransfer.Pair(Guid.NewGuid(), outgoing, incoming);

        Assert.AreEqual(-100m, CashflowCalculator.BalanceEffect(outgoing));
        Assert.AreEqual(108m, CashflowCalculator.BalanceEffect(incoming));
        Assert.AreEqual(0m, CashflowCalculator.ExpenseEffect(outgoing));
        Assert.AreEqual(0m, CashflowCalculator.IncomeEffect(incoming));
    }

    [TestMethod]
    public void TransferRequiresOppositeDirectionsOnDifferentAccounts()
    {
        // Scenario: two outgoing movements or two movements on one account are proposed as a transfer; both invalid pairings are rejected.
        var accountId = Guid.NewGuid();
        var first = createTransaction(accountId, new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);
        var sameAccount = createTransaction(accountId, new Money(10), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income);
        var alsoOutgoing = createTransaction(Guid.NewGuid(), new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);

        Assert.ThrowsExactly<DomainRuleException>(() => InternalTransfer.Pair(Guid.NewGuid(), first, sameAccount));
        Assert.ThrowsExactly<DomainRuleException>(() => InternalTransfer.Pair(Guid.NewGuid(), first, alsoOutgoing));
    }

    [TestMethod]
    public void UnlinkRestoresOriginalTypes()
    {
        // Scenario: a user corrects a paired transfer; unlinking restores the source expense and destination income classifications and their default categories.
        var outgoing = createTransaction(Guid.NewGuid(), new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);
        var incoming = createTransaction(Guid.NewGuid(), new Money(10), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income);
        var transfer = InternalTransfer.Pair(Guid.NewGuid(), outgoing, incoming);

        transfer.Unlink(outgoing, incoming);

        Assert.AreEqual(TransactionType.Expense, outgoing.Type);
        Assert.AreEqual(TransactionType.Income, incoming.Type);
        Assert.AreEqual(Category.NotCategorizedId, outgoing.CategoryId);
    }

    [TestMethod]
    public void ReviewItemsHaveNoBalanceOrReportEffect()
    {
        // Scenario: a zero-value imported row needs review; it contributes nothing to account balance, income, or expense calculations.
        var review = Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 2,
            new TransactionDetails(Guid.NewGuid(), new DateOnly(2026, 8, 14), new Money(0), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense),
            Currency.Eur, null, new string('B', 64), 1, "row");

        Assert.AreEqual(0m, CashflowCalculator.BalanceEffect(review));
        Assert.AreEqual(0m, CashflowCalculator.ExpenseEffect(review));
    }

    private static Transaction createTransaction(Guid accountId, Money amount, Currency currency, TransactionDirection direction, TransactionType type) =>
        Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 2,
            new TransactionDetails(accountId, new DateOnly(2026, 8, 14), amount, currency, direction, type),
            currency, null, new string('C', 64), 1, null);
}
