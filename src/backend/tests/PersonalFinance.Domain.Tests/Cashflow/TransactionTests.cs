using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Tests.Cashflow;

[TestClass]
public sealed class TransactionTests
{
    [TestMethod]
    public void ParserErrorsKeepImportedRowInReviewUntilCorrected()
    {
        // Scenario: a parser reports a row-local error despite usable financial fields; the raw row and error remain reviewable until explicit correction validates it.
        var accountId = Guid.NewGuid();
        var details = new TransactionDetails(accountId, new DateOnly(2026, 8, 22), new Money(10), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);
        var transaction = Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 1, details, Currency.Eur, null, new string('A', 64), 1, "raw,row", ["Unrecognized booking code."]);

        Assert.AreEqual(TransactionStatus.NeedsReview, transaction.Status);
        CollectionAssert.Contains(transaction.ValidationErrors.ToArray(), "Unrecognized booking code.");
        Assert.AreEqual("raw,row", transaction.RawCsvRow);

        transaction.Correct(details, Currency.Eur);

        Assert.AreEqual(TransactionStatus.Valid, transaction.Status);
        Assert.IsEmpty(transaction.ValidationErrors);
        Assert.IsNull(transaction.RawCsvRow);
    }

    [TestMethod]
    public void CompleteImportedExpenseBecomesValidAndDefaultsItsCategory()
    {
        // Scenario: a complete EUR outgoing row has no category; it becomes valid, uses Not Categorized, and discards review-only raw data.
        var transaction = createTransaction(validDetails(), Currency.Eur, "raw,row");

        Assert.AreEqual(TransactionStatus.Valid, transaction.Status);
        Assert.AreEqual(Category.NotCategorizedId, transaction.CategoryId);
        Assert.IsNull(transaction.RawCsvRow);
    }

    [TestMethod]
    public void ZeroOrCurrencyMismatchedRowsNeedReview()
    {
        // Scenario: one row has no financial movement and another charges the wrong account currency; neither may affect balances or reports.
        var zero = createTransaction(validDetails() with { ChargedAmount = new Money(0) }, Currency.Eur, "zero,row");
        var wrongCurrency = createTransaction(validDetails() with { ChargedCurrency = Currency.Usd }, Currency.Eur, "usd,row");

        Assert.AreEqual(TransactionStatus.NeedsReview, zero.Status);
        Assert.AreEqual(TransactionStatus.NeedsReview, wrongCurrency.Status);
        Assert.IsNotEmpty(zero.ValidationErrors);
        Assert.IsNotNull(zero.RawCsvRow);
    }

    [TestMethod]
    public void UserCorrectionPromotesReviewItemAndClearsRawData()
    {
        // Scenario: an imported row lacks its date; after the user supplies complete financial fields it becomes valid and raw CSV review data is removed.
        var transaction = createTransaction(validDetails() with { EffectiveDate = null }, Currency.Eur, "incomplete,row");

        transaction.Correct(validDetails(), Currency.Eur);

        Assert.AreEqual(TransactionStatus.Valid, transaction.Status);
        Assert.IsNull(transaction.RawCsvRow);
    }

    [TestMethod]
    public void ForeignPurchasePreservesOriginalAndChargedValues()
    {
        // Scenario: a USD purchase is converted and charged to a EUR account; both monetary values remain available while EUR drives account reporting.
        var details = validDetails() with { OriginalAmount = new Money(12), OriginalCurrency = Currency.Usd, ChargedAmount = new Money(11.10m) };
        var transaction = createTransaction(details, Currency.Eur, null);

        Assert.AreEqual(12m, transaction.OriginalAmount!.Value.Amount);
        Assert.AreEqual(Currency.Usd, transaction.OriginalCurrency);
        Assert.AreEqual(11.10m, transaction.ChargedAmount!.Value.Amount);
    }

    [TestMethod]
    public void TransferCannotReceiveCategory()
    {
        // Scenario: a transaction is explicitly classified as a transfer; assigning a spending category is rejected and the category remains empty.
        var transaction = createTransaction(validDetails() with { Type = TransactionType.Transfer }, Currency.Eur, null);

        Assert.ThrowsExactly<DomainRuleException>(() => transaction.AssignCategory(Guid.NewGuid(), true));
        Assert.IsNull(transaction.CategoryId);
    }

    private static Transaction createTransaction(TransactionDetails details, Currency accountCurrency, string? rawRow) =>
        Transaction.Import(Guid.NewGuid(), Guid.NewGuid(), 2, details, accountCurrency, null, new string('A', 64), 1, rawRow);

    private static TransactionDetails validDetails() => new(
        Guid.NewGuid(),
        new DateOnly(2026, 8, 14),
        new Money(42.50m),
        Currency.Eur,
        TransactionDirection.Outgoing,
        TransactionType.Expense,
        Counterparty: "Market");
}
