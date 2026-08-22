using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Tests.Cashflow;

[TestClass]
public sealed class ProcessImportServiceTests
{
    [TestMethod]
    public async Task MixedStatementPersistsValidAndReviewRowsAndReconciles()
    {
        // Scenario: one valid row and one parser-invalid row are imported; both persist, only the valid movement reconciles, and cleanup follows durable completion.
        var store = createStore();
        store.Statement = new ParsedStatement(
            store.Accounts[0].Iban.Value,
            [
                row(1, 25, TransactionDirection.Incoming),
                row(2, 0, TransactionDirection.Outgoing, ["Amount was blank."])
            ],
            100, 125, Currency.Eur);
        var service = createService(store);

        await service.ProcessAsync(store.Batches[0].Id, CancellationToken.None);

        var batch = store.Batches[0];
        Assert.AreEqual(ImportBatchStatus.Completed, batch.Status);
        Assert.AreEqual(ReconciliationStatus.Reconciled, batch.ReconciliationStatus);
        Assert.AreEqual(1, batch.ValidRows);
        Assert.AreEqual(1, batch.NeedsReviewRows);
        Assert.HasCount(2, store.Transactions);
        Assert.HasCount(2, store.Checkpoints);
        Assert.AreEqual(TransactionStatus.NeedsReview, store.Transactions[1].Status);
        CollectionAssert.Contains(store.Transactions[1].ValidationErrors.ToArray(), "Amount was blank.");
        Assert.IsEmpty(batch.StorageReference);
        CollectionAssert.AreEqual(new[] { "opaque/file" }, store.DeletedReferences);
        Assert.AreEqual(1, store.DetectedTransactionIds.Count);
    }

    [TestMethod]
    public async Task RepeatedCompletedDeliveryIsIdempotentAndCanRecoverCleanup()
    {
        // Scenario: processing commits but file deletion initially fails; repeated delivery deletes the retained reference without duplicating transactions or attempts.
        var store = createStore();
        store.Statement = new ParsedStatement(null, [row(1, 10, TransactionDirection.Outgoing)], null, null, null);
        store.FailDeleteOnce = true;
        var service = createService(store);

        await Assert.ThrowsExactlyAsync<IOException>(() => service.ProcessAsync(store.Batches[0].Id, CancellationToken.None));
        Assert.AreEqual(ImportBatchStatus.Completed, store.Batches[0].Status);
        Assert.AreEqual("opaque/file", store.Batches[0].StorageReference);

        await service.ProcessAsync(store.Batches[0].Id, CancellationToken.None);

        Assert.HasCount(1, store.Transactions);
        Assert.HasCount(1, store.Batches[0].Attempts);
        Assert.IsEmpty(store.Batches[0].StorageReference);
    }

    [TestMethod]
    public async Task ReconciliationMismatchCompletesWithWarning()
    {
        // Scenario: statement balances do not match valid movements; canonical rows remain imported and the completed batch exposes a reconciliation warning.
        var store = createStore();
        store.Statement = new ParsedStatement(null, [row(1, 10, TransactionDirection.Incoming)], 100, 999, Currency.Eur);
        var service = createService(store);

        await service.ProcessAsync(store.Batches[0].Id, CancellationToken.None);

        Assert.AreEqual(ImportBatchStatus.Completed, store.Batches[0].Status);
        Assert.AreEqual(ReconciliationStatus.Mismatch, store.Batches[0].ReconciliationStatus);
        StringAssert.Contains(store.Batches[0].Outcome, "reconciliation warning");
        Assert.HasCount(1, store.Transactions);
    }

    [TestMethod]
    public async Task ExistingStableBankIdIsSkippedAsExactDuplicate()
    {
        // Scenario: an overlapping statement repeats a bank-provided transaction ID; the row is counted as duplicate and no second canonical transaction is created.
        var store = createStore();
        var existingDetails = row(1, 10, TransactionDirection.Outgoing).Details with { AccountId = store.Accounts[0].Id };
        var existing = Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 1,
            existingDetails,
            Currency.Eur, "BANK-1",
            DuplicateFingerprint.Create(store.Accounts[0].Id, existingDetails.EffectiveDate!.Value, existingDetails.ChargedAmount!.Value, Currency.Eur, null, null),
            DuplicateFingerprint.CurrentVersion, null);
        store.Transactions.Add(existing);
        store.Statement = new ParsedStatement(null, [row(1, 10, TransactionDirection.Outgoing, bankTransactionId: " BANK-1 ")], null, null, null);
        var service = createService(store);

        await service.ProcessAsync(store.Batches[0].Id, CancellationToken.None);

        Assert.HasCount(1, store.Transactions);
        Assert.AreEqual(1, store.Batches[0].DuplicateRows);
        Assert.AreEqual(0, store.Batches[0].ValidRows);
    }

    [TestMethod]
    public async Task StableBankIdWithDifferentFinancialDataCreatesReviewConflict()
    {
        // Scenario: a bank ID already identifies a different amount; the incoming row is retained for review and counted as a conflict without overwriting the canonical record.
        var store = createStore();
        var existingDetails = row(1, 10, TransactionDirection.Outgoing).Details with { AccountId = store.Accounts[0].Id };
        store.Transactions.Add(Transaction.Import(
            Guid.NewGuid(), Guid.NewGuid(), 1, existingDetails, Currency.Eur, "BANK-1",
            DuplicateFingerprint.Create(store.Accounts[0].Id, existingDetails.EffectiveDate!.Value, existingDetails.ChargedAmount!.Value, Currency.Eur, null, null),
            DuplicateFingerprint.CurrentVersion, null));
        store.Statement = new ParsedStatement(null, [row(1, 20, TransactionDirection.Outgoing, bankTransactionId: "BANK-1")], null, null, null);
        var service = createService(store);

        await service.ProcessAsync(store.Batches[0].Id, CancellationToken.None);

        Assert.HasCount(2, store.Transactions);
        var conflict = store.Transactions[1];
        Assert.AreEqual(TransactionStatus.NeedsReview, conflict.Status);
        Assert.AreEqual("row-1", conflict.RawCsvRow);
        Assert.AreEqual(1, store.Batches[0].ConflictRows);
        Assert.AreEqual(0, store.Batches[0].DuplicateRows);
        StringAssert.Contains(conflict.ValidationErrors.Single(), "materially different");
    }

    [TestMethod]
    public async Task IbanMismatchFailsAttemptRetainsFileAndSanitizesError()
    {
        // Scenario: the CSV identifies another account; processing fails durably, retains the source for retry, and stores a bounded single-line error.
        var store = createStore();
        store.Statement = new ParsedStatement("NL02ABNA0123456789", [row(1, 10, TransactionDirection.Outgoing)], null, null, null);
        var service = createService(store);

        await Assert.ThrowsExactlyAsync<ApplicationRuleException>(() => service.ProcessAsync(store.Batches[0].Id, CancellationToken.None));

        var batch = store.Batches[0];
        Assert.AreEqual(ImportBatchStatus.Failed, batch.Status);
        Assert.AreEqual("opaque/file", batch.StorageReference);
        Assert.HasCount(1, batch.Attempts);
        Assert.IsFalse(batch.Attempts[0].ErrorSummary!.Contains('\n'));
        Assert.IsEmpty(store.Transactions);
        Assert.IsEmpty(store.DeletedReferences);
    }

    private static ProcessImportService createService(ProcessStore store) =>
        new(store, store, store, store, store, store, new SequentialIdentifierGenerator(), store, store);

    private static ProcessStore createStore()
    {
        var ownerId = Guid.NewGuid();
        var account = BankAccount.Create(Guid.NewGuid(), BankProvider.AbnAmro, new Iban("NL91ABNA0417164300"), Currency.Eur, [ownerId]);
        var batch = ImportBatch.Queue(Guid.NewGuid(), account.Id, account.Bank, "statement.csv", "opaque/file", DateTimeOffset.UtcNow);
        var store = new ProcessStore();
        store.Accounts.Add(account);
        store.Batches.Add(batch);
        return store;
    }

    private static ParsedStatementRow row(
        int number,
        decimal amount,
        TransactionDirection direction,
        IReadOnlyList<string>? errors = null,
        string? bankTransactionId = null) =>
        new(
            number,
            new TransactionDetails(
                Guid.Empty, new DateOnly(2026, 8, 22), new Money(amount), Currency.Eur,
                direction, direction == TransactionDirection.Incoming ? TransactionType.Income : TransactionType.Expense),
            bankTransactionId,
            $"row-{number}",
            errors ?? []);

    private sealed class ProcessStore :
        IImportBatchRepository,
        IBankAccountRepository,
        ITransactionRepository,
        IImportFileStore,
        IBankStatementParserResolver,
        IBankStatementParser,
        ITransferDetector,
        IClock,
        IUnitOfWork
    {
        public List<ImportBatch> Batches { get; } = [];
        public List<BankAccount> Accounts { get; } = [];
        public List<Transaction> Transactions { get; } = [];
        public List<BalanceCheckpoint> Checkpoints { get; } = [];
        public List<string> DeletedReferences { get; } = [];
        public List<Guid> DetectedTransactionIds { get; } = [];
        public ParsedStatement Statement { get; set; } = new(null, [], null, null, null);
        public bool FailDeleteOnce { get; set; }
        public DateTimeOffset UtcNow { get; private set; } = new(2026, 8, 22, 10, 0, 0, TimeSpan.Zero);
        public BankProvider Bank => BankProvider.AbnAmro;

        public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken) { Batches.Add(batch); return Task.CompletedTask; }
        Task<ImportBatch?> IImportBatchRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Batches.SingleOrDefault(item => item.Id == id));
        public Task<PagedResult<ImportBatch>> ListAsync(int page, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddCheckpointAsync(BalanceCheckpoint checkpoint, CancellationToken cancellationToken) { Checkpoints.Add(checkpoint); return Task.CompletedTask; }
        public void Remove(ImportBatch batch) => Batches.Remove(batch);

        Task IBankAccountRepository.AddAsync(BankAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<BankAccount?> IBankAccountRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Accounts.SingleOrDefault(item => item.Id == id));
        Task<IReadOnlyList<BankAccount>> IBankAccountRepository.ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BankAccount>>(Accounts);
        public Task<bool> ExistsAsync(BankProvider bank, Iban iban, Guid? excludingId, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<bool> HasImportHistoryAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);
        public void Remove(BankAccount account) => throw new NotSupportedException();

        public Task AddAsync(Transaction transaction, CancellationToken cancellationToken) { Transactions.Add(transaction); return Task.CompletedTask; }
        Task<Transaction?> ITransactionRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Transactions.SingleOrDefault(item => item.Id == id));
        public Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Transaction?> FindByBankTransactionIdAsync(Guid accountId, string bankTransactionId, CancellationToken cancellationToken) =>
            Task.FromResult(Transactions.FirstOrDefault(item => item.AccountId == accountId && item.BankTransactionId == bankTransactionId));
        public Task<bool> FingerprintExistsAsync(Guid accountId, string fingerprint, int version, CancellationToken cancellationToken) =>
            Task.FromResult(Transactions.Any(item => item.AccountId == accountId && item.DuplicateFingerprint == fingerprint && item.FingerprintVersion == version));
        public Task<IReadOnlyList<Transaction>> FindTransferCandidatesAsync(Transaction transaction, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Transaction>>([]);

        public byte[] GetConcurrencyToken(Transaction transaction) => [];

        public void SetExpectedConcurrencyToken(Transaction transaction, byte[] expectedToken) => throw new NotSupportedException();

        public Task<string> SaveAsync(Stream content, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Stream> OpenReadAsync(string storageReference, CancellationToken cancellationToken) => Task.FromResult<Stream>(new MemoryStream("csv"u8.ToArray()));
        public Task DeleteAsync(string storageReference, CancellationToken cancellationToken)
        {
            if (FailDeleteOnce) { FailDeleteOnce = false; throw new IOException("Simulated cleanup failure."); }
            DeletedReferences.Add(storageReference);
            return Task.CompletedTask;
        }

        public IBankStatementParser Resolve(BankProvider bank) => bank == Bank ? this : throw new NotSupportedException();
        public Task<ParsedStatement> ParseAsync(Stream content, CancellationToken cancellationToken) => Task.FromResult(Statement);
        public Task<InternalTransfer?> DetectAsync(Guid transactionId, CancellationToken cancellationToken)
        {
            DetectedTransactionIds.Add(transactionId);
            return Task.FromResult<InternalTransfer?>(null);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            UtcNow = UtcNow.AddSeconds(1);
            return Task.CompletedTask;
        }
    }
}
