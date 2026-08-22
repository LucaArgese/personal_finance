using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class QueueImportServiceTests
{
    [TestMethod]
    public async Task ValidCsvCreatesBatchAndOutboxIntentAtomically()
    {
        // Scenario: a readable CSV is submitted for an existing account; opaque storage, queued metadata, and one stable-ID outbox intent are committed together.
        var store = new QueueStore();
        var account = createAccount();
        store.Accounts.Add(account);
        var service = createService(store);
        await using var content = new MemoryStream("date,amount\n2026-08-22,10"u8.ToArray());

        var batchId = await service.QueueAsync(account.Id, "statement.csv", content, CancellationToken.None);

        Assert.HasCount(1, store.Batches);
        var batch = store.Batches[0];
        Assert.AreEqual(batchId, batch.Id);
        Assert.AreEqual(account.Bank, batch.Bank);
        Assert.AreEqual("opaque/generated", batch.StorageReference);
        CollectionAssert.AreEqual(new[] { batchId }, store.OutboxBatchIds);
        Assert.AreEqual(1, store.SaveCount);
    }

    [TestMethod]
    public async Task SubmissionRejectsMissingAccountAndInvalidCsvBeforeStorage()
    {
        // Scenario: an unknown account and an empty non-CSV upload are submitted; both are rejected without creating files, batches, or outbox work.
        var store = new QueueStore();
        var service = createService(store);
        await using var content = new MemoryStream();

        var missing = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.QueueAsync(Guid.NewGuid(), "statement.csv", content, CancellationToken.None));
        var account = createAccount();
        store.Accounts.Add(account);
        var invalid = await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() =>
            service.QueueAsync(account.Id, "statement.txt", content, CancellationToken.None));

        Assert.AreEqual(ApplicationErrorCode.NotFound, missing.Code);
        Assert.AreEqual(ApplicationErrorCode.Validation, invalid.Code);
        Assert.AreEqual(0, store.FileSaveCount);
        Assert.IsEmpty(store.Batches);
    }

    [TestMethod]
    public async Task DurableSubmissionFailureDeletesPreviouslyStoredFile()
    {
        // Scenario: file storage succeeds but the database transaction fails; the opaque file is deleted so partial submission leaves no retained upload.
        var store = new QueueStore { FailCommit = true };
        var account = createAccount();
        store.Accounts.Add(account);
        var service = createService(store);
        await using var content = new MemoryStream("header\nvalue"u8.ToArray());

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            service.QueueAsync(account.Id, "statement.csv", content, CancellationToken.None));

        CollectionAssert.AreEqual(new[] { "opaque/generated" }, store.DeletedReferences);
    }

    private static QueueImportService createService(QueueStore store) =>
        new(store, store, store, store, new SequentialIdentifierGenerator(), store, store);

    private static BankAccount createAccount()
    {
        var ownerId = Guid.NewGuid();
        return BankAccount.Create(Guid.NewGuid(), BankProvider.Bunq, new Iban("NL91ABNA0417164300"), Currency.Eur, [ownerId]);
    }

    private sealed class QueueStore :
        IBankAccountRepository,
        IImportFileStore,
        IImportBatchRepository,
        IImportJobOutbox,
        IClock,
        IUnitOfWork
    {
        public List<BankAccount> Accounts { get; } = [];
        public List<ImportBatch> Batches { get; } = [];
        public List<Guid> OutboxBatchIds { get; } = [];
        public List<string> DeletedReferences { get; } = [];
        public DateTimeOffset UtcNow { get; } = new(2026, 8, 22, 10, 0, 0, TimeSpan.Zero);
        public bool FailCommit { get; init; }
        public int FileSaveCount { get; private set; }
        public int SaveCount { get; private set; }

        public Task AddAsync(BankAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<BankAccount?> IBankAccountRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Accounts.SingleOrDefault(account => account.Id == id));
        Task<IReadOnlyList<BankAccount>> IBankAccountRepository.ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BankAccount>>(Accounts);
        public Task<bool> ExistsAsync(BankProvider bank, Iban iban, Guid? excludingId, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<bool> HasImportHistoryAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);
        public void Remove(BankAccount account) => throw new NotSupportedException();

        public Task<string> SaveAsync(Stream content, CancellationToken cancellationToken)
        {
            FileSaveCount++;
            return Task.FromResult("opaque/generated");
        }

        public Task<Stream> OpenReadAsync(string storageReference, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(string storageReference, CancellationToken cancellationToken)
        {
            DeletedReferences.Add(storageReference);
            return Task.CompletedTask;
        }

        public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken)
        {
            Batches.Add(batch);
            return Task.CompletedTask;
        }

        public Task<ImportBatch?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Batches.SingleOrDefault(batch => batch.Id == id));
        public Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddCheckpointAsync(BalanceCheckpoint checkpoint, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Remove(ImportBatch batch) => Batches.Remove(batch);

        public Task AddImportJobAsync(Guid batchId, CancellationToken cancellationToken)
        {
            OutboxBatchIds.Add(batchId);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (FailCommit)
            {
                throw new InvalidOperationException("Simulated transaction failure.");
            }

            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
