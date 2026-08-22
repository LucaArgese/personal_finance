using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class PersistenceAdapterTests
{
    [TestMethod]
    public async Task RepositoriesPersistHydrateAndDeterministicallyPageCashflowData()
    {
        // Scenario: domain aggregates are saved through adapters, a fresh context reloads joint ownership, and equal-date transactions use ID as a stable pagination tie-breaker.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var firstOwner = FamilyMember.Create(Guid.NewGuid(), "First owner");
        var secondOwner = FamilyMember.Create(Guid.NewGuid(), "Second owner");
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [firstOwner.Id, secondOwner.Id]);
        var batch = ImportBatch.Queue(Guid.NewGuid(), account.Id, account.Bank, "statement.csv", "opaque", DateTimeOffset.UtcNow);
        await database.Context.FamilyMembers.AddRangeAsync(firstOwner, secondOwner);
        var accounts = new BankAccountRepository(database.Context);
        await accounts.AddAsync(account, CancellationToken.None);
        await database.Context.ImportBatches.AddAsync(batch);
        var first = transaction(Guid.Parse("10000000-0000-0000-0000-000000000001"), batch.Id, account.Id, 10, TransactionDirection.Outgoing, TransactionType.Expense, Category.NotCategorizedId, "A");
        var second = transaction(Guid.Parse("20000000-0000-0000-0000-000000000001"), batch.Id, account.Id, 20, TransactionDirection.Incoming, TransactionType.Income, Category.NotCategorizedId, "B");
        await database.Context.Transactions.AddRangeAsync(first, second);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var reloaded = await accounts.GetAsync(account.Id, CancellationToken.None);
        var page = await new TransactionRepository(database.Context).ListAsync(new TransactionFilter(Page: 1, PageSize: 1, SortBy: "effectiveDate", Descending: false), CancellationToken.None);

        CollectionAssert.AreEquivalent(new[] { firstOwner.Id, secondOwner.Id }, reloaded!.OwnerIds.ToArray());
        Assert.AreEqual(2, page.TotalCount);
        Assert.AreEqual(first.Id, page.Items.Single().Id);
    }

    [TestMethod]
    public async Task ReportsSeparateCurrenciesRollUpChildrenAndExcludeTransfersAndReviewItems()
    {
        // Scenario: valid EUR and USD income/expense rows include uncategorized data and a child category; reports separate currencies, roll the child into its parent, and exclude transfer/review rows.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var owner = FamilyMember.Create(Guid.NewGuid(), "Owner");
        await database.Context.FamilyMembers.AddAsync(owner);
        var eurAccount = BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL91ABNA0417164300"), Currency.Eur, [owner.Id]);
        var usdAccount = BankAccount.Create(Guid.NewGuid(), BankProvider.Revolut, new Iban("GB82WEST12345698765432"), Currency.Usd, [owner.Id]);
        var accounts = new BankAccountRepository(database.Context);
        await accounts.AddAsync(eurAccount, CancellationToken.None);
        await accounts.AddAsync(usdAccount, CancellationToken.None);
        var eurBatch = ImportBatch.Queue(Guid.NewGuid(), eurAccount.Id, eurAccount.Bank, "eur.csv", "eur", DateTimeOffset.UtcNow);
        var usdBatch = ImportBatch.Queue(Guid.NewGuid(), usdAccount.Id, usdAccount.Bank, "usd.csv", "usd", DateTimeOffset.UtcNow);
        await database.Context.ImportBatches.AddRangeAsync(eurBatch, usdBatch);
        var child = await database.Context.Categories.AsNoTracking().FirstAsync(item => item.ParentId != null);
        var parent = await database.Context.Categories.AsNoTracking().SingleAsync(item => item.Id == child.ParentId);
        await database.Context.Transactions.AddRangeAsync(
            transaction(Guid.NewGuid(), eurBatch.Id, eurAccount.Id, 100, TransactionDirection.Incoming, TransactionType.Income, Category.NotCategorizedId, "C"),
            transaction(Guid.NewGuid(), eurBatch.Id, eurAccount.Id, 25, TransactionDirection.Outgoing, TransactionType.Expense, child.Id, "D"),
            transaction(Guid.NewGuid(), usdBatch.Id, usdAccount.Id, 50, TransactionDirection.Incoming, TransactionType.Income, Category.NotCategorizedId, "E", Currency.Usd),
            transaction(Guid.NewGuid(), eurBatch.Id, eurAccount.Id, 999, TransactionDirection.Outgoing, TransactionType.Transfer, null, "F"),
            reviewTransaction(Guid.NewGuid(), eurBatch.Id, eurAccount.Id));
        await database.Context.SaveChangesAsync();
        var repository = new TransactionRepository(database.Context);
        var reports = new CashflowReportReader(database.Context);

        var cashflow = await reports.GetCashflowAsync(new TransactionFilter(), ReportGrouping.Month, CancellationToken.None);
        var categories = await reports.GetCategoriesAsync(new TransactionFilter(), CancellationToken.None);
        var day = await reports.GetCashflowAsync(new TransactionFilter(From: new DateOnly(2026, 8, 1), To: new DateOnly(2026, 8, 1), AccountId: eurAccount.Id, OwnerId: owner.Id, CategoryId: child.Id, Type: TransactionType.Expense, Direction: TransactionDirection.Outgoing, Currency: Currency.Eur, Counterparty: "D"), ReportGrouping.Day, CancellationToken.None);
        var year = await reports.GetCashflowAsync(new TransactionFilter(Currency: Currency.Usd), ReportGrouping.Year, CancellationToken.None);
        var balances = await reports.GetAccountBalancesAsync(new TransactionFilter(OwnerId: owner.Id, Currency: Currency.Usd), CancellationToken.None);

        Assert.HasCount(2, cashflow);
        Assert.AreEqual(75m, cashflow.Single(item => item.Currency == Currency.Eur).NetCashflow);
        Assert.AreEqual(50m, cashflow.Single(item => item.Currency == Currency.Usd).NetCashflow);
        Assert.AreEqual(25m, categories.Single(item => item.CategoryId == parent.Id).Expenses);
        Assert.IsTrue(categories.Any(item => item.CategoryId == Category.NotCategorizedId));
        Assert.AreEqual("2026-08-01", day.Single().Period);
        Assert.AreEqual(25m, day.Single().Expenses);
        Assert.AreEqual("2026", year.Single().Period);
        Assert.HasCount(1, balances);
        Assert.AreEqual(50m, balances[usdAccount.Id]);
    }

    [TestMethod]
    public async Task UnitOfWorkMapsDuplicateAndConcurrentWritesToApplicationOutcomes()
    {
        // Scenario: two contexts race on one row and a duplicate fingerprint is inserted; provider exceptions become stable concurrency and conflict results at the application boundary.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var owner = FamilyMember.Create(Guid.NewGuid(), "Owner");
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [owner.Id]);
        var batch = ImportBatch.Queue(Guid.NewGuid(), account.Id, account.Bank, "statement.csv", "opaque", DateTimeOffset.UtcNow);
        await database.Context.FamilyMembers.AddAsync(owner);
        var accountRepository = new BankAccountRepository(database.Context);
        await accountRepository.AddAsync(account, CancellationToken.None);
        await database.Context.ImportBatches.AddAsync(batch);
        var original = transaction(Guid.NewGuid(), batch.Id, account.Id, 10, TransactionDirection.Outgoing, TransactionType.Expense, Category.NotCategorizedId, "U");
        await database.Context.Transactions.AddAsync(original);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var competingOptions = new DbContextOptionsBuilder<CashflowDbContext>().UseSqlServer(database.Context.Database.GetConnectionString()).Options;
        await using var competing = new CashflowDbContext(competingOptions);
        var first = await database.Context.Transactions.SingleAsync(item => item.Id == original.Id);
        var second = await competing.Transactions.SingleAsync(item => item.Id == original.Id);
        first.Correct(new TransactionDetails(account.Id, first.EffectiveDate, new Money(11), Currency.Eur, first.Direction, first.Type, CategoryId: first.CategoryId), Currency.Eur);
        second.Correct(new TransactionDetails(account.Id, second.EffectiveDate, new Money(12), Currency.Eur, second.Direction, second.Type, CategoryId: second.CategoryId), Currency.Eur);
        await new EfUnitOfWork(database.Context, new BankAccountRepository(database.Context), new TransactionRepository(database.Context), new ImportBatchRepository(database.Context)).SaveChangesAsync(CancellationToken.None);
        var concurrency = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => new EfUnitOfWork(competing, new BankAccountRepository(competing), new TransactionRepository(competing), new ImportBatchRepository(competing)).SaveChangesAsync(CancellationToken.None));

        competing.ChangeTracker.Clear();
        await competing.Transactions.AddAsync(transaction(Guid.NewGuid(), batch.Id, account.Id, 13, TransactionDirection.Outgoing, TransactionType.Expense, Category.NotCategorizedId, "U"));
        var duplicate = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => new EfUnitOfWork(competing, new BankAccountRepository(competing), new TransactionRepository(competing), new ImportBatchRepository(competing)).SaveChangesAsync(CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.Concurrency, concurrency.Code);
        Assert.AreEqual(ApplicationErrorCode.Conflict, duplicate.Code);
    }

    private static Transaction transaction(Guid id, Guid batchId, Guid accountId, decimal amount, TransactionDirection direction, TransactionType type, Guid? categoryId, string fingerprint, Currency currency = Currency.Eur) =>
        Transaction.Import(id, batchId, 1, new TransactionDetails(accountId, new DateOnly(2026, 8, 1), new Money(amount), currency, direction, type, Counterparty: fingerprint, CategoryId: categoryId), currency, null, fingerprint.PadRight(64, fingerprint[0]), 1, null);

    private static Transaction reviewTransaction(Guid id, Guid batchId, Guid accountId) =>
        Transaction.Import(id, batchId, 1, new TransactionDetails(accountId, new DateOnly(2026, 8, 1), new Money(0), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense), Currency.Eur, null, new string('R', 64), 1, "raw");
}
