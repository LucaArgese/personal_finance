using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class ImportOutboxTests
{
    [TestMethod]
    public async Task BatchAndIntentCommitTogetherAndRepeatedDispatchIsIdempotent()
    {
        // Scenario: a queued batch and outbox intent share one EF transaction; one dispatch submits only its stable ID and later polling cannot submit the completed intent again.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var clock = new TestClock();
        var ids = new TestIdentifiers();
        var batch = await seedBatch(database.Context);
        await new ImportJobOutbox(database.Context, ids, clock).AddImportJobAsync(batch.Id, CancellationToken.None);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var jobs = new RecordingSubmitter();
        var dispatcher = new ImportOutboxDispatcher(database.Context, jobs, ids, clock);

        var first = await dispatcher.DispatchAsync(10, CancellationToken.None);
        var repeated = await dispatcher.DispatchAsync(10, CancellationToken.None);
        var record = await database.Context.ImportJobOutbox.AsNoTracking().SingleAsync();

        Assert.AreEqual(1, first);
        Assert.AreEqual(0, repeated);
        CollectionAssert.AreEqual(new[] { batch.Id }, jobs.BatchIds);
        Assert.IsNotNull(record.DispatchedAtUtc);
        Assert.AreEqual("job-1", record.BackgroundJobId);
        Assert.AreEqual(1, record.DispatchAttempts);
    }

    [TestMethod]
    public async Task FailedOrAbandonedDispatchCanRecoverWithoutLosingIntent()
    {
        // Scenario: submission is accepted but the dispatcher observes a failure, and another row has an expired crash claim; both remain recoverable and duplicate delivery is tolerated by the idempotent target workflow.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var clock = new TestClock();
        var ids = new TestIdentifiers();
        var firstBatch = await seedBatch(database.Context);
        var secondBatch = await seedBatch(database.Context, BankProvider.Bunq, "NL02ABNA0123456789");
        var outbox = new ImportJobOutbox(database.Context, ids, clock);
        await outbox.AddImportJobAsync(firstBatch.Id, CancellationToken.None);
        await outbox.AddImportJobAsync(secondBatch.Id, CancellationToken.None);
        await database.Context.SaveChangesAsync();
        var stale = await database.Context.ImportJobOutbox.SingleAsync(item => item.ImportBatchId == secondBatch.Id);
        stale.ClaimToken = Guid.NewGuid();
        stale.ClaimedAtUtc = clock.UtcNow.AddMinutes(-6);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var jobs = new RecordingSubmitter { FailOnceAfterAccepting = true };
        var dispatcher = new ImportOutboxDispatcher(database.Context, jobs, ids, clock);

        Assert.AreEqual(0, await dispatcher.DispatchAsync(1, CancellationToken.None));
        Assert.AreEqual(2, await dispatcher.DispatchAsync(2, CancellationToken.None));
        var records = await database.Context.ImportJobOutbox.AsNoTracking().ToListAsync();

        Assert.HasCount(3, jobs.BatchIds);
        Assert.IsTrue(jobs.BatchIds.GroupBy(id => id).Any(group => group.Count() == 2));
        Assert.IsTrue(records.All(record => record.DispatchedAtUtc.HasValue && record.ClaimToken is null));
    }

    private static async Task<ImportBatch> seedBatch(CashflowDbContext context, BankProvider bank = BankProvider.AbnAmro, string iban = "NL91ABNA0417164300")
    {
        var owner = FamilyMember.Create(Guid.NewGuid(), $"Owner {Guid.NewGuid():N}");
        var account = BankAccount.Create(Guid.NewGuid(), bank, new Iban(iban), Currency.Eur, [owner.Id]);
        var batch = ImportBatch.Queue(Guid.NewGuid(), account.Id, bank, "statement.csv", Guid.NewGuid().ToString("N") + ".csv", DateTimeOffset.UtcNow);
        await context.FamilyMembers.AddAsync(owner);
        await new BankAccountRepository(context).AddAsync(account, CancellationToken.None);
        await context.ImportBatches.AddAsync(batch);
        return batch;
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 8, 22, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class TestIdentifiers : IIdentifierGenerator
    {
        public Guid NewId() => Guid.NewGuid();
    }

    private sealed class RecordingSubmitter : IImportJobSubmitter
    {
        public List<Guid> BatchIds { get; } = [];
        public bool FailOnceAfterAccepting { get; set; }

        public Task<string> SubmitAsync(Guid batchId, CancellationToken cancellationToken)
        {
            BatchIds.Add(batchId);
            if (FailOnceAfterAccepting)
            {
                FailOnceAfterAccepting = false;
                throw new InvalidOperationException("Temporary submission failure.\nNo sensitive details.");
            }
            return Task.FromResult($"job-{BatchIds.Count}");
        }
    }
}
