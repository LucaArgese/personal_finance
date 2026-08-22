using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class TransactionAndTransferServiceTests
{
    [TestMethod]
    public async Task TransactionUpdateUsesAuthoritativeAccountCurrency()
    {
        // Scenario: a user corrects an imported transaction; the account's persisted currency drives validation and the complete correction becomes valid.
        var store = new InMemoryCashflowStore();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [Guid.NewGuid()]);
        store.Accounts.Add(account);
        var transaction = createTransaction(account.Id, Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(0));
        store.Transactions.Add(transaction);
        var service = new TransactionService(store, store, store, store);
        var details = new TransactionDetails(account.Id, new DateOnly(2026, 8, 14), new Money(25), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense);

        await service.UpdateAsync(transaction.Id, details, Currency.Eur, CancellationToken.None);

        Assert.AreEqual(TransactionStatus.Valid, transaction.Status);
        Assert.AreEqual(Category.NotCategorizedId, transaction.CategoryId);
        Assert.IsNull(transaction.RawCsvRow);
    }

    [TestMethod]
    public async Task TransactionCorrectionRequiresCurrentOpaqueConcurrencyToken()
    {
        // Scenario: a client submits a stale opaque token with a complete financial correction; the application reports concurrency and leaves the transaction unchanged.
        var store = new InMemoryCashflowStore();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [Guid.NewGuid()]);
        store.Accounts.Add(account);
        var transaction = createTransaction(account.Id, Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(10));
        store.Transactions.Add(transaction);
        var service = new TransactionService(store, store, store, store);
        var details = new TransactionDetails(account.Id, transaction.EffectiveDate, new Money(20), Currency.Eur, transaction.Direction, transaction.Type);

        var exception = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.UpdateAsync(transaction.Id, details, Currency.Eur, [0, 1, 2], CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.Concurrency, exception.Code);
        Assert.AreEqual(10m, transaction.ChargedAmount!.Value.Amount);
    }

    [TestMethod]
    public async Task TransactionCreateAndDeleteRemainDeliberatelyDisabled()
    {
        // Scenario: V1 exposes future-compatible operations but does not allow manual transaction creation or deletion.
        var store = new InMemoryCashflowStore();
        var service = new TransactionService(store, store, store, store);

        var create = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(service.CreateDisabledAsync);
        var delete = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(service.DeleteDisabledAsync);

        Assert.AreEqual(ApplicationErrorCode.Disabled, create.Code);
        Assert.AreEqual(ApplicationErrorCode.Disabled, delete.Code);
    }

    [TestMethod]
    public async Task AutomaticTransferPairsOnlyOneUnambiguousCandidate()
    {
        // Scenario: one same-day opposite movement exists on another account; automatic detection links it and repeated detection is idempotent.
        var store = new InMemoryCashflowStore();
        var outgoing = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(50));
        var incoming = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income, new Money(50));
        store.Transactions.AddRange([outgoing, incoming]);
        var service = new TransferService(store, store, new SequentialIdentifierGenerator(), store);

        var transfer = await service.DetectAsync(outgoing.Id, CancellationToken.None);
        var repeated = await service.DetectAsync(outgoing.Id, CancellationToken.None);

        Assert.IsNotNull(transfer);
        Assert.IsNull(repeated);
        Assert.AreEqual(TransactionType.Transfer, outgoing.Type);
    }

    [TestMethod]
    public async Task AmbiguousTransferCandidatesRemainUnchanged()
    {
        // Scenario: two matching destination movements exist; automatic detection makes no guess and the original expense remains reportable.
        var store = new InMemoryCashflowStore();
        var outgoing = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(50));
        store.Transactions.AddRange([
            outgoing,
            createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income, new Money(50)),
            createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income, new Money(50))]);
        var service = new TransferService(store, store, new SequentialIdentifierGenerator(), store);

        var transfer = await service.DetectAsync(outgoing.Id, CancellationToken.None);

        Assert.IsNull(transfer);
        Assert.AreEqual(TransactionType.Expense, outgoing.Type);
    }

    [TestMethod]
    public async Task TransferDetectionLeavesUnmatchedMovementUnchanged()
    {
        // Scenario: no opposite same-day movement exists on another account; detection returns no pair and preserves the original transaction type.
        var store = new InMemoryCashflowStore();
        var outgoing = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(50));
        store.Transactions.Add(outgoing);
        var service = new TransferService(store, store, new SequentialIdentifierGenerator(), store);

        var transfer = await service.DetectAsync(outgoing.Id, CancellationToken.None);

        Assert.IsNull(transfer);
        Assert.AreEqual(TransactionType.Expense, outgoing.Type);
        Assert.IsEmpty(store.Transfers);
    }

    [TestMethod]
    public async Task TransferDetectionSupportsCrossCurrencyAccounts()
    {
        // Scenario: same-day opposite movements use different account currencies and amounts; they can still represent one internal cross-currency transfer.
        var store = new InMemoryCashflowStore();
        var outgoing = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(100));
        var incoming = createTransaction(Guid.NewGuid(), Currency.Usd, TransactionDirection.Incoming, TransactionType.Income, new Money(108));
        store.Transactions.AddRange([outgoing, incoming]);
        var service = new TransferService(store, store, new SequentialIdentifierGenerator(), store);

        var transfer = await service.DetectAsync(outgoing.Id, CancellationToken.None);

        Assert.IsNotNull(transfer);
        Assert.AreEqual(transfer.Id, outgoing.InternalTransferId);
        Assert.AreEqual(transfer.Id, incoming.InternalTransferId);
    }

    [TestMethod]
    public async Task ManualTransferPairCanBeUnlinkedAndRestoresPreviousTypes()
    {
        // Scenario: a user manually pairs two movements and later corrects that decision; unlinking restores their prior expense and income meanings.
        var store = new InMemoryCashflowStore();
        var outgoing = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(50));
        var incoming = createTransaction(Guid.NewGuid(), Currency.Eur, TransactionDirection.Incoming, TransactionType.Income, new Money(50));
        store.Transactions.AddRange([outgoing, incoming]);
        var service = new TransferService(store, store, new SequentialIdentifierGenerator(), store);

        var transfer = await service.PairAsync(outgoing.Id, incoming.Id, CancellationToken.None);
        await service.UnlinkAsync(transfer.Id, CancellationToken.None);

        Assert.AreEqual(TransactionType.Expense, outgoing.Type);
        Assert.AreEqual(TransactionType.Income, incoming.Type);
        Assert.IsNull(outgoing.InternalTransferId);
        Assert.IsNull(incoming.InternalTransferId);
        Assert.IsEmpty(store.Transfers);
    }

    [TestMethod]
    public async Task TransactionListRejectsUnboundedPagingAndUnknownSorts()
    {
        // Scenario: an API client requests an excessive page or arbitrary property sort; both inputs are rejected before reaching persistence.
        var store = new InMemoryCashflowStore();
        var service = new TransactionService(store, store, store, store);

        Assert.ThrowsExactly<ApplicationRuleException>(() => service.ListAsync(new TransactionFilter(PageSize: 201), CancellationToken.None));
        Assert.ThrowsExactly<ApplicationRuleException>(() => service.ListAsync(new TransactionFilter(SortBy: "rawCsvRow"), CancellationToken.None));
        await Task.CompletedTask;
    }

    [TestMethod]
    public async Task TransactionListAppliesEveryFilterStableSortAndPage()
    {
        // Scenario: transactions vary by date, account owner, category, type, direction, currency, and counterparty; the fully filtered request returns the stable amount-sorted second page only.
        var store = new InMemoryCashflowStore();
        var ownerId = Guid.NewGuid();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL91ABNA0417164300"), Currency.Eur, [ownerId]);
        store.Accounts.Add(account);
        var first = createTransaction(account.Id, Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(10));
        var second = createTransaction(account.Id, Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, new Money(20));
        first.Correct(new TransactionDetails(account.Id, new DateOnly(2026, 8, 14), first.ChargedAmount, Currency.Eur, first.Direction, first.Type, Counterparty: "Example first", CategoryId: Category.NotCategorizedId), Currency.Eur);
        second.Correct(new TransactionDetails(account.Id, new DateOnly(2026, 8, 15), second.ChargedAmount, Currency.Eur, second.Direction, second.Type, Counterparty: "Example second", CategoryId: Category.NotCategorizedId), Currency.Eur);
        store.Transactions.AddRange([first, second, createTransaction(Guid.NewGuid(), Currency.Usd, TransactionDirection.Incoming, TransactionType.Income, new Money(30))]);
        var service = new TransactionService(store, store, store, store);

        var result = await service.ListAsync(new TransactionFilter(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31), account.Id, ownerId, Category.NotCategorizedId, TransactionType.Expense, TransactionDirection.Outgoing, Currency.Eur, "Example", 2, 1, "amount", false), CancellationToken.None);

        Assert.AreEqual(2, result.TotalCount);
        Assert.AreEqual(second.Id, result.Items.Single().Id);
    }

    private static Transaction createTransaction(Guid accountId, Currency currency, TransactionDirection direction, TransactionType type, Money amount) =>
        Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 2,
            new TransactionDetails(accountId, new DateOnly(2026, 8, 14), amount, currency, direction, type),
            currency, null, new string('D', 64), 1, amount.Amount == 0 ? "raw" : null);
}
