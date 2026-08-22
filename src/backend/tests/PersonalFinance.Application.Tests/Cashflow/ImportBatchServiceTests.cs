using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Imports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class ImportBatchServiceTests
{
    [TestMethod]
    public async Task ProcessingBatchCanCompleteWithDurableOutcomeAndCounts()
    {
        // Scenario: processing succeeds with every row outcome represented; completion records dates, counters, reconciliation, and blocks later retry or deletion.
        var clock = new StubClock(new DateTimeOffset(2026, 8, 22, 10, 0, 0, TimeSpan.Zero));
        var store = new ImportStore();
        var batch = createBatch(clock.UtcNow);
        store.Batches.Add(batch);
        var service = new ImportBatchService(store, store, new SequentialIdentifierGenerator(), clock, store);
        await service.StartAttemptAsync(batch.Id, CancellationToken.None);
        clock.UtcNow = clock.UtcNow.AddMinutes(2);

        await service.CompleteAsync(
            batch.Id, 10, 6, 2, 1, 1,
            new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 22),
            ReconciliationStatus.Reconciled, "Imported with review items.", CancellationToken.None);

        Assert.AreEqual(ImportBatchStatus.Completed, batch.Status);
        Assert.AreEqual(10, batch.TotalRows);
        Assert.AreEqual(6, batch.ValidRows);
        Assert.AreEqual(clock.UtcNow, batch.CompletedAtUtc);
        Assert.AreEqual("Imported with review items.", batch.Outcome);
        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.RetryAsync(batch.Id, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.DeleteAsync(batch.Id, CancellationToken.None));
    }

    [TestMethod]
    public async Task FailedBatchCanBeRetriedWithRecordedAttempts()
    {
        // Scenario: a queued batch fails once and is retried; timestamps, sanitized failure, and attempt history remain durable while the batch returns to queued.
        var clock = new StubClock(new DateTimeOffset(2026, 8, 22, 10, 0, 0, TimeSpan.Zero));
        var store = new ImportStore();
        var batch = createBatch(clock.UtcNow);
        store.Batches.Add(batch);
        var service = new ImportBatchService(store, store, new SequentialIdentifierGenerator(), clock, store);

        await service.StartAttemptAsync(batch.Id, CancellationToken.None);
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        await service.FailAttemptAsync(batch.Id, "Provider temporarily unavailable.", CancellationToken.None);
        await service.RetryAsync(batch.Id, CancellationToken.None);

        Assert.AreEqual(ImportBatchStatus.Queued, batch.Status);
        Assert.HasCount(1, batch.Attempts);
        Assert.AreEqual("Provider temporarily unavailable.", batch.Attempts[0].ErrorSummary);
        Assert.IsNull(batch.CompletedAtUtc);
    }

    [TestMethod]
    public async Task OnlyFailedBatchCanBeDeletedWithItsRetainedFile()
    {
        // Scenario: deletion is rejected while queued; after failure the retained file is removed before the durable batch record is deleted.
        var clock = new StubClock(DateTimeOffset.UtcNow);
        var store = new ImportStore();
        var batch = createBatch(clock.UtcNow);
        store.Batches.Add(batch);
        var service = new ImportBatchService(store, store, new SequentialIdentifierGenerator(), clock, store);

        await Assert.ThrowsExactlyAsync<DomainRuleException>(() => service.DeleteAsync(batch.Id, CancellationToken.None));
        await service.StartAttemptAsync(batch.Id, CancellationToken.None);
        await service.FailAttemptAsync(batch.Id, "Invalid statement.", CancellationToken.None);
        await service.DeleteAsync(batch.Id, CancellationToken.None);

        Assert.IsEmpty(store.Batches);
        CollectionAssert.AreEqual(new[] { "opaque/file" }, store.DeletedReferences);
    }

    [TestMethod]
    public async Task FileCleanupFailureRetainsFailedBatchForRecovery()
    {
        // Scenario: retained-file deletion fails; the failed batch remains visible and no database save records a deletion that did not complete.
        var clock = new StubClock(DateTimeOffset.UtcNow);
        var store = new ImportStore { FailDelete = true };
        var batch = createBatch(clock.UtcNow);
        store.Batches.Add(batch);
        var service = new ImportBatchService(store, store, new SequentialIdentifierGenerator(), clock, store);
        await service.StartAttemptAsync(batch.Id, CancellationToken.None);
        await service.FailAttemptAsync(batch.Id, "Invalid statement.", CancellationToken.None);
        var savesBeforeDelete = store.SaveCount;

        await Assert.ThrowsExactlyAsync<IOException>(() => service.DeleteAsync(batch.Id, CancellationToken.None));

        Assert.HasCount(1, store.Batches);
        Assert.AreEqual(savesBeforeDelete, store.SaveCount);
    }

    [TestMethod]
    public async Task BatchQueriesValidatePagingAndReportMissingIdentity()
    {
        // Scenario: clients request an unknown batch and invalid pagination; distinct not-found and validation outcomes are returned before persistence work.
        var clock = new StubClock(DateTimeOffset.UtcNow);
        var store = new ImportStore();
        var service = new ImportBatchService(store, store, new SequentialIdentifierGenerator(), clock, store);

        var missing = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.GetAsync(Guid.NewGuid(), CancellationToken.None));
        var paging = Assert.ThrowsExactly<ApplicationRuleException>(() => service.ListAsync(0, 50, CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.NotFound, missing.Code);
        Assert.AreEqual(ApplicationErrorCode.Validation, paging.Code);
    }

    private static ImportBatch createBatch(DateTimeOffset queuedAtUtc) => ImportBatch.Queue(
        Guid.NewGuid(), Guid.NewGuid(), BankProvider.AbnAmro, "statement.csv", "opaque/file", queuedAtUtc);

    private sealed class StubClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    private sealed class ImportStore : IImportBatchRepository, IImportFileStore, IUnitOfWork
    {
        public List<ImportBatch> Batches { get; } = [];
        public List<string> DeletedReferences { get; } = [];
        public bool FailDelete { get; init; }
        public int SaveCount { get; private set; }

        public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken)
        {
            Batches.Add(batch);
            return Task.CompletedTask;
        }

        public Task<ImportBatch?> GetAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Batches.SingleOrDefault(batch => batch.Id == id));

        public Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken)
        {
            var items = Batches.Skip((page - 1) * pageSize).Take(pageSize).ToArray();
            return Task.FromResult(new PagedResult<ImportBatch>(items, page, pageSize, Batches.Count));
        }

        public Task AddCheckpointAsync(BalanceCheckpoint checkpoint, CancellationToken cancellationToken) => Task.CompletedTask;

        public void Remove(ImportBatch batch) => Batches.Remove(batch);

        public Task<string> SaveAsync(Stream content, CancellationToken cancellationToken) => Task.FromResult("opaque/file");

        public Task<Stream> OpenReadAsync(string storageReference, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream());

        public Task DeleteAsync(string storageReference, CancellationToken cancellationToken)
        {
            if (FailDelete)
            {
                throw new IOException("Simulated cleanup failure.");
            }

            DeletedReferences.Add(storageReference);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
