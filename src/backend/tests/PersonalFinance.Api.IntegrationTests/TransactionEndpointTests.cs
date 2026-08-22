using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Api.Cashflow;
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
}
