using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.EndToEndTests;

[TestClass]
[DoNotParallelize]
public sealed class ProviderImportEndToEndTests
{
    [TestMethod]
    public async Task AbnAmroImportReconcilesReportsCleansFileAndDeduplicatesReimport()
    {
        // Scenario: a valid ABN AMRO EUR statement traverses upload, queue, parser, SQL, reconciliation, reporting, cleanup, and identical reimport; canonical rows remain unique.
        await using var harness = await CashflowEndToEndHarness.CreateAsync();
        var accountId = await createAccount(harness, BankProvider.AbnAmro, Currency.Eur, "NL91ABNA0417164300", ["Owner"]);
        const string csv = "accountNumber;currency;transactionDate;balanceBefore;balanceAfter;amount;description;counterpartyName;transactionId\nNL91ABNA0417164300;EUR;20260801;1000,00;974,50;-25,50;Groceries;Example Market;ABN-1\nNL91ABNA0417164300;EUR;20260802;974,50;1074,50;100,00;Salary;Example Employer;ABN-2";

        var firstId = await import(harness, accountId, "abn.csv", csv);
        var secondId = await import(harness, accountId, "abn-again.csv", csv);
        const string conflictCsv = "accountNumber;currency;transactionDate;balanceBefore;balanceAfter;amount;description;counterpartyName;transactionId\nNL91ABNA0417164300;EUR;20260801;1000,00;970,00;-30,00;Changed groceries;Example Market;ABN-1";
        var conflictId = await import(harness, accountId, "abn-conflict.csv", conflictCsv);
        using var scope = harness.CreateScope();
        var batches = scope.ServiceProvider.GetRequiredService<ImportBatchService>();
        var first = await batches.GetAsync(firstId, CancellationToken.None);
        var second = await batches.GetAsync(secondId, CancellationToken.None);
        var conflict = await batches.GetAsync(conflictId, CancellationToken.None);
        var transactions = await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Transactions.AsNoTracking().ToListAsync();
        var checkpointCount = await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().BalanceCheckpoints.CountAsync();
        var report = await scope.ServiceProvider.GetRequiredService<ReportService>().GetCashflowAsync(new TransactionFilter(AccountId: accountId), ReportGrouping.Month, CancellationToken.None);

        Assert.AreEqual(ReconciliationStatus.Reconciled, first.ReconciliationStatus);
        Assert.AreEqual(2, first.ValidRows);
        Assert.AreEqual(2, second.DuplicateRows);
        Assert.AreEqual(1, conflict.ConflictRows);
        Assert.AreEqual(6, checkpointCount);
        Assert.HasCount(3, transactions);
        Assert.AreEqual(TransactionStatus.NeedsReview, transactions.Single(item => item.ImportBatchId == conflictId).Status);
        Assert.AreEqual(74.5m, report.Single().NetCashflow);
        Assert.IsEmpty(Directory.GetFiles(harness.StorageRoot));
    }

    [TestMethod]
    public async Task BunqMixedRowsPersistValidAndDurableReviewDetails()
    {
        // Scenario: a Bunq statement mixes one valid row with malformed and zero-value rows; valid data contributes while review rows and their sanitized source errors survive SQL reload.
        await using var harness = await CashflowEndToEndHarness.CreateAsync();
        var accountId = await createAccount(harness, BankProvider.Bunq, Currency.Eur, "NL91ABNA0417164300", ["Owner"]);
        const string csv = "Date,Amount,Currency,Account,Description,Transaction ID,Balance\n2026-08-01,-12.34,EUR,NL91ABNA0417164300,Valid,B-1,987.66\nnot-a-date,bad,GBP,NL91ABNA0417164300,Broken,B-2,987.66\n2026-08-02,0,EUR,NL91ABNA0417164300,Zero,B-3,987.66";

        var batchId = await import(harness, accountId, "bunq.csv", csv);
        using var scope = harness.CreateScope();
        var batch = await scope.ServiceProvider.GetRequiredService<ImportBatchService>().GetAsync(batchId, CancellationToken.None);
        var page = await scope.ServiceProvider.GetRequiredService<TransactionService>().ListAsync(new TransactionFilter(AccountId: accountId), CancellationToken.None);

        Assert.AreEqual(1, batch.ValidRows);
        Assert.AreEqual(2, batch.NeedsReviewRows);
        Assert.HasCount(2, page.Items.Where(item => item.Status == TransactionStatus.NeedsReview));
        Assert.IsTrue(page.Items.Where(item => item.Status == TransactionStatus.NeedsReview).All(item => item.ValidationErrors.Count > 0 && item.RawCsvRow is not null));
        Assert.IsEmpty(Directory.GetFiles(harness.StorageRoot));

        var service = scope.ServiceProvider.GetRequiredService<TransactionService>();
        var review = page.Items.Single(item => item.BankTransactionId == "B-2");
        var token = service.GetConcurrencyToken(review);
        await service.UpdateAsync(review.Id, new TransactionDetails(accountId, new DateOnly(2026, 8, 2), new Money(20), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, Counterparty: "Corrected"), Currency.Eur, token, CancellationToken.None);
        Assert.AreEqual(TransactionStatus.Valid, review.Status);
        Assert.IsNull(review.RawCsvRow);
        Assert.IsEmpty(review.ValidationErrors);
    }

    [TestMethod]
    public async Task RevolutForeignAmountAndUsdAccountRemainCurrencySeparated()
    {
        // Scenario: Revolut imports a USD original amount charged in EUR and another USD-balance account; canonical values remain distinct and household reporting never converts currencies.
        await using var harness = await CashflowEndToEndHarness.CreateAsync();
        var eurAccount = await createAccount(harness, BankProvider.Revolut, Currency.Eur, "NL91ABNA0417164300", ["Owner"]);
        var usdAccount = await createAccount(harness, BankProvider.Revolut, Currency.Usd, "GB82WEST12345698765432", ["Owner"]);
        const string eurCsv = "Type,Completed Date,Description,Amount,Currency,State,Balance,Transaction ID,IBAN,Original Amount,Original Currency\nCARD_PAYMENT,2026-08-01 12:00:00,USD Merchant,-9.20,EUR,COMPLETED,990.80,R-1,NL91ABNA0417164300,-10.00,USD";
        const string usdCsv = "Type,Completed Date,Description,Amount,Currency,State,Balance,Transaction ID,IBAN\nTRANSFER,2026-08-01 12:00:00,USD Income,50.00,USD,COMPLETED,50.00,R-2,GB82WEST12345698765432";

        await import(harness, eurAccount, "revolut-eur.csv", eurCsv);
        await import(harness, usdAccount, "revolut-usd.csv", usdCsv);
        using var scope = harness.CreateScope();
        var page = await scope.ServiceProvider.GetRequiredService<TransactionService>().ListAsync(new TransactionFilter(), CancellationToken.None);
        var report = await scope.ServiceProvider.GetRequiredService<ReportService>().GetCashflowAsync(new TransactionFilter(), ReportGrouping.Month, CancellationToken.None);

        var foreign = page.Items.Single(item => item.AccountId == eurAccount);
        Assert.AreEqual(10m, foreign.OriginalAmount!.Value.Amount);
        Assert.AreEqual(Currency.Usd, foreign.OriginalCurrency);
        Assert.HasCount(2, report);
        Assert.AreEqual(-9.2m, report.Single(item => item.Currency == Currency.Eur).NetCashflow);
        Assert.AreEqual(50m, report.Single(item => item.Currency == Currency.Usd).NetCashflow);
    }

    [TestMethod]
    public async Task TransfersJointOwnershipAndCategoryRollupRemainConsistent()
    {
        // Scenario: a joint-account movement has one unambiguous internal counterpart plus an ordinary categorized expense; owner filters do not divide values, transfers affect balances but not cash-flow, and child totals roll into the parent.
        await using var harness = await CashflowEndToEndHarness.CreateAsync();
        Guid firstOwnerId;
        Guid secondOwnerId;
        Guid outgoingAccount;
        Guid incomingAccount;
        Guid ambiguousIncomingOne;
        Guid ambiguousIncomingTwo;
        Guid ambiguousOutgoing;
        using (var scope = harness.CreateScope())
        {
            var members = scope.ServiceProvider.GetRequiredService<FamilyMemberService>();
            firstOwnerId = (await members.CreateAsync("First owner", CancellationToken.None)).Id;
            secondOwnerId = (await members.CreateAsync("Second owner", CancellationToken.None)).Id;
            var accounts = scope.ServiceProvider.GetRequiredService<BankAccountService>();
            outgoingAccount = (await accounts.CreateAsync(BankProvider.Bunq, "NL91ABNA0417164300", Currency.Eur, [firstOwnerId, secondOwnerId], CancellationToken.None)).Id;
            incomingAccount = (await accounts.CreateAsync(BankProvider.Bunq, "NL02ABNA0123456789", Currency.Eur, [firstOwnerId], CancellationToken.None)).Id;
            ambiguousIncomingOne = (await accounts.CreateAsync(BankProvider.Bunq, "GB82WEST12345698765432", Currency.Eur, [firstOwnerId], CancellationToken.None)).Id;
            ambiguousIncomingTwo = (await accounts.CreateAsync(BankProvider.Bunq, "DE89370400440532013000", Currency.Eur, [firstOwnerId], CancellationToken.None)).Id;
            ambiguousOutgoing = (await accounts.CreateAsync(BankProvider.Bunq, "FR1420041010050500013M02606", Currency.Eur, [firstOwnerId], CancellationToken.None)).Id;
        }
        await import(harness, outgoingAccount, "out.csv", "Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-01,-50.00,EUR,NL91ABNA0417164300,Internal out,T-OUT\n2026-08-02,-20.00,EUR,NL91ABNA0417164300,Ordinary expense,T-EXP");
        await import(harness, incomingAccount, "in.csv", "Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-01,50.00,EUR,NL02ABNA0123456789,Internal in,T-IN");
        await import(harness, ambiguousIncomingOne, "ambiguous-in-1.csv", "Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-03,30.00,EUR,GB82WEST12345698765432,Ambiguous in one,A-IN-1");
        await import(harness, ambiguousIncomingTwo, "ambiguous-in-2.csv", "Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-03,30.00,EUR,DE89370400440532013000,Ambiguous in two,A-IN-2");
        await import(harness, ambiguousOutgoing, "ambiguous-out.csv", "Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-03,-30.00,EUR,FR1420041010050500013M02606,Ambiguous out,A-OUT");

        using var verification = harness.CreateScope();
        var transactionService = verification.ServiceProvider.GetRequiredService<TransactionService>();
        var all = await transactionService.ListAsync(new TransactionFilter(), CancellationToken.None);
        var ambiguousOut = all.Items.Single(item => item.BankTransactionId == "A-OUT");
        var ambiguousIn = all.Items.Single(item => item.BankTransactionId == "A-IN-1");
        Assert.IsNull(ambiguousOut.InternalTransferId);
        await verification.ServiceProvider.GetRequiredService<TransferService>().PairAsync(ambiguousOut.Id, ambiguousIn.Id, CancellationToken.None);
        var expense = all.Items.Single(item => item.BankTransactionId == "T-EXP");
        var categories = verification.ServiceProvider.GetRequiredService<CategoryService>();
        var parent = await categories.CreateAsync("Custom parent", null, CancellationToken.None);
        var child = await categories.CreateAsync("Custom child", parent.Id, CancellationToken.None);
        var correction = new TransactionDetails(expense.AccountId, expense.EffectiveDate, expense.ChargedAmount, expense.ChargedCurrency, expense.Direction, expense.Type, Counterparty: expense.Counterparty, BankReference: expense.BankReference, CategoryId: child.Id);
        await transactionService.UpdateAsync(expense.Id, correction, Currency.Eur, transactionService.GetConcurrencyToken(expense), CancellationToken.None);
        var reports = verification.ServiceProvider.GetRequiredService<ReportService>();
        var cashflow = await reports.GetCashflowAsync(new TransactionFilter(OwnerId: secondOwnerId), ReportGrouping.Month, CancellationToken.None);
        var balance = await reports.GetAccountBalancesAsync(new TransactionFilter(), CancellationToken.None);
        var categoryTotals = await reports.GetCategoriesAsync(new TransactionFilter(), CancellationToken.None);
        var ownerTransactions = await transactionService.ListAsync(new TransactionFilter(OwnerId: secondOwnerId), CancellationToken.None);

        Assert.HasCount(4, all.Items.Where(item => item.Type == TransactionType.Transfer));
        Assert.AreEqual(20m, cashflow.Single().Expenses);
        Assert.AreEqual(-70m, balance[outgoingAccount]);
        Assert.AreEqual(50m, balance[incomingAccount]);
        Assert.HasCount(2, ownerTransactions.Items);
        Assert.AreEqual(20m, categoryTotals.Single(item => item.CategoryId == parent.Id).Expenses);
    }

    private static async Task<Guid> createAccount(CashflowEndToEndHarness harness, BankProvider bank, Currency currency, string iban, string[] owners)
    {
        using var scope = harness.CreateScope();
        var memberService = scope.ServiceProvider.GetRequiredService<FamilyMemberService>();
        var ownerIds = new List<Guid>();
        foreach (var owner in owners) ownerIds.Add((await memberService.CreateAsync(owner + Guid.NewGuid().ToString("N"), CancellationToken.None)).Id);
        return (await scope.ServiceProvider.GetRequiredService<BankAccountService>().CreateAsync(bank, iban, currency, ownerIds, CancellationToken.None)).Id;
    }

    private static async Task<Guid> import(CashflowEndToEndHarness harness, Guid accountId, string filename, string csv)
    {
        Guid batchId;
        using (var scope = harness.CreateScope())
        {
            await using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
            batchId = await scope.ServiceProvider.GetRequiredService<QueueImportService>().QueueAsync(accountId, filename, content, CancellationToken.None);
        }
        using (var scope = harness.CreateScope()) await scope.ServiceProvider.GetRequiredService<ProcessImportService>().ProcessAsync(batchId, CancellationToken.None);
        return batchId;
    }
}
