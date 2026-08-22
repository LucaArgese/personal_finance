using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
[DoNotParallelize]
public sealed class TransactionEndpointTests
{
    [TestMethod]
    public async Task StaleCorrectionReturnsConflictAndCurrentReviewPromotionSucceeds()
    {
        // Scenario: a review transaction is read with its opaque rowversion, changed concurrently, then corrected with stale and current tokens; stale data gets 409 and the current correction promotes it to valid.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        var (transactionId, accountId) = await seedReviewTransaction(factory.Services);
        using var client = factory.CreateClient();
        var original = await client.GetFromJsonAsync<TransactionEndpoints.Response>($"/api/v1/cashflow/transactions/{transactionId}");
        await changeNotes(factory.Services, transactionId, "Concurrent change");
        var staleRequest = request(accountId, original!.ConcurrencyToken!);

        var stale = await client.PutAsJsonAsync($"/api/v1/cashflow/transactions/{transactionId}/review", staleRequest);
        var current = await client.GetFromJsonAsync<TransactionEndpoints.Response>($"/api/v1/cashflow/transactions/{transactionId}");
        var promotedResponse = await client.PutAsJsonAsync($"/api/v1/cashflow/transactions/{transactionId}/review", request(accountId, current!.ConcurrencyToken!));
        var promoted = await promotedResponse.Content.ReadFromJsonAsync<TransactionEndpoints.Response>();

        Assert.AreEqual(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, promotedResponse.StatusCode);
        Assert.AreEqual(TransactionStatus.Valid, promoted!.Status);
        Assert.IsEmpty(promoted.ValidationErrors);
    }

    [TestMethod]
    public async Task FiltersPaginationTransferAndReportsUseCanonicalExclusionRules()
    {
        // Scenario: valid, review, and opposite movements are seeded; HTTP filtering and paging are deterministic, manual pairing succeeds, and reports exclude transfers/review while retaining uncategorized expense.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        var seeded = await seedReportTransactions(factory.Services);
        using var client = factory.CreateClient();

        var page = await client.GetFromJsonAsync<TransactionEndpoints.PageResponse>($"/api/v1/cashflow/transactions?ownerId={seeded.OwnerId}&direction=Outgoing&page=1&pageSize=2&sortBy=amount&descending=false");
        var pairedResponse = await client.PostAsJsonAsync("/api/v1/cashflow/transactions/transfers", new TransactionEndpoints.TransferRequest(seeded.OutgoingId, seeded.IncomingId));
        var paired = await pairedResponse.Content.ReadFromJsonAsync<TransactionEndpoints.TransferResponse>();
        var cashflow = await client.GetFromJsonAsync<CashflowReportPoint[]>("/api/v1/cashflow/reports/cash-flow?grouping=Month");
        var categories = await client.GetFromJsonAsync<CategoryReportPoint[]>("/api/v1/cashflow/reports/categories");
        var unpaired = await client.DeleteAsync($"/api/v1/cashflow/transactions/transfers/{paired!.Id}");

        Assert.AreEqual(3, page!.TotalCount);
        Assert.HasCount(2, page.Items);
        Assert.AreEqual(HttpStatusCode.OK, pairedResponse.StatusCode);
        Assert.AreEqual(20m, cashflow!.Single().Expenses);
        Assert.AreEqual(20m, categories!.Single(item => item.CategoryId == Category.NotCategorizedId).Expenses);
        Assert.AreEqual(HttpStatusCode.NoContent, unpaired.StatusCode);
    }

    private static TransactionEndpoints.UpdateRequest request(Guid accountId, string token) =>
        new(accountId, new DateOnly(2026, 8, 1), 25m, Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense, null, null, "Example", "Reference", null, Category.NotCategorizedId, Currency.Eur, token);

    private static async Task<(Guid TransactionId, Guid AccountId)> seedReviewTransaction(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CashflowDbContext>();
        var owner = FamilyMember.Create(Guid.NewGuid(), "Owner");
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [owner.Id]);
        var batch = ImportBatch.Queue(Guid.NewGuid(), account.Id, account.Bank, "review.csv", "review.csv", DateTimeOffset.UtcNow);
        var transaction = Transaction.Import(Guid.NewGuid(), batch.Id, 1, new TransactionDetails(account.Id, null, new Money(0), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense), Currency.Eur, null, new string('Q', 64), 1, "raw");
        await context.FamilyMembers.AddAsync(owner);
        await new BankAccountRepository(context).AddAsync(account, CancellationToken.None);
        await context.ImportBatches.AddAsync(batch);
        await context.Transactions.AddAsync(transaction);
        await context.SaveChangesAsync();
        return (transaction.Id, account.Id);
    }

    private static async Task changeNotes(IServiceProvider services, Guid transactionId, string notes)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CashflowDbContext>();
        var transaction = await context.Transactions.FindAsync(transactionId) ?? throw new AssertFailedException("Seeded transaction was not found.");
        transaction.Correct(new TransactionDetails(transaction.AccountId, transaction.EffectiveDate, transaction.ChargedAmount, Currency.Eur, transaction.Direction, transaction.Type, Notes: notes), Currency.Eur);
        await context.SaveChangesAsync();
    }

    private static async Task<(Guid OwnerId, Guid OutgoingId, Guid IncomingId)> seedReportTransactions(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CashflowDbContext>();
        var owner = FamilyMember.Create(Guid.NewGuid(), "Owner");
        var outgoingAccount = BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL91ABNA0417164300"), Currency.Eur, [owner.Id]);
        var incomingAccount = BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL02ABNA0123456789"), Currency.Eur, [owner.Id]);
        var outgoingBatch = ImportBatch.Queue(Guid.NewGuid(), outgoingAccount.Id, outgoingAccount.Bank, "out.csv", "out.csv", DateTimeOffset.UtcNow);
        var incomingBatch = ImportBatch.Queue(Guid.NewGuid(), incomingAccount.Id, incomingAccount.Bank, "in.csv", "in.csv", DateTimeOffset.UtcNow);
        var outgoing = imported(Guid.NewGuid(), outgoingBatch.Id, outgoingAccount.Id, 50, TransactionDirection.Outgoing, "O");
        var incoming = imported(Guid.NewGuid(), incomingBatch.Id, incomingAccount.Id, 50, TransactionDirection.Incoming, "I");
        var expense = imported(Guid.NewGuid(), outgoingBatch.Id, outgoingAccount.Id, 20, TransactionDirection.Outgoing, "E");
        var review = Transaction.Import(Guid.NewGuid(), outgoingBatch.Id, 3, new TransactionDetails(outgoingAccount.Id, new DateOnly(2026, 8, 1), new Money(0), Currency.Eur, TransactionDirection.Outgoing, TransactionType.Expense), Currency.Eur, null, new string('R', 64), 1, "raw");
        await context.FamilyMembers.AddAsync(owner);
        var accounts = new BankAccountRepository(context);
        await accounts.AddAsync(outgoingAccount, CancellationToken.None);
        await accounts.AddAsync(incomingAccount, CancellationToken.None);
        await context.ImportBatches.AddRangeAsync(outgoingBatch, incomingBatch);
        var repository = new TransactionRepository(context);
        await repository.AddAsync(outgoing, CancellationToken.None);
        await repository.AddAsync(incoming, CancellationToken.None);
        await repository.AddAsync(expense, CancellationToken.None);
        await repository.AddAsync(review, CancellationToken.None);
        await context.SaveChangesAsync();
        return (owner.Id, outgoing.Id, incoming.Id);
    }

    private static Transaction imported(Guid id, Guid batchId, Guid accountId, decimal amount, TransactionDirection direction, string fingerprint) =>
        Transaction.Import(id, batchId, 1, new TransactionDetails(accountId, new DateOnly(2026, 8, 1), new Money(amount), Currency.Eur, direction, direction == TransactionDirection.Outgoing ? TransactionType.Expense : TransactionType.Income), Currency.Eur, null, fingerprint.PadRight(64, fingerprint[0]), 1, null);
}
