using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Domain.Tests.Imports;

[TestClass]
public sealed class ImportBatchTests
{
    [TestMethod]
    public void CompletedBatchCapturesCountsAndBecomesImmutableForDeletion()
    {
        // Scenario: processing finishes with valid, review, duplicate, and conflict rows; all counts are retained and completed history cannot be deleted.
        var batch = createBatch();
        batch.StartAttempt(Guid.NewGuid(), DateTimeOffset.UtcNow);
        batch.Complete(DateTimeOffset.UtcNow, 10, 6, 2, 1, 1, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), ReconciliationStatus.Reconciled, "Imported.");

        Assert.AreEqual(ImportBatchStatus.Completed, batch.Status);
        Assert.AreEqual(6, batch.ValidRows);
        Assert.AreEqual("opaque/file", batch.StorageReference);
        batch.MarkFileDeleted();
        Assert.AreEqual(string.Empty, batch.StorageReference);
        Assert.ThrowsExactly<DomainRuleException>(batch.EnsureCanDelete);
    }

    [TestMethod]
    public void FailedBatchAllowsOnlyThreeTotalAttempts()
    {
        // Scenario: processing fails repeatedly; two retries follow the initial execution and a fourth execution is rejected.
        var batch = createBatch();
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            batch.StartAttempt(Guid.NewGuid(), DateTimeOffset.UtcNow);
            batch.FailAttempt(DateTimeOffset.UtcNow, $"Failure {attempt}");
            if (attempt < 3)
            {
                batch.QueueRetry();
            }
        }

        Assert.AreEqual(ImportBatchStatus.Failed, batch.Status);
        Assert.HasCount(3, batch.Attempts);
        Assert.ThrowsExactly<DomainRuleException>(batch.QueueRetry);
        batch.EnsureCanDelete();
    }

    [TestMethod]
    public void RowCountsMustAddUpToTotal()
    {
        // Scenario: a completed batch reports inconsistent outcome counters; completion is rejected so its log cannot lie about processed rows.
        var batch = createBatch();
        batch.StartAttempt(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.ThrowsExactly<DomainRuleException>(() =>
            batch.Complete(DateTimeOffset.UtcNow, 5, 5, 1, 0, 0, null, null, ReconciliationStatus.Unavailable, "Invalid counts"));
    }

    private static ImportBatch createBatch() => ImportBatch.Queue(
        Guid.NewGuid(), Guid.NewGuid(), BankProvider.AbnAmro, "statement.csv", "opaque/file", DateTimeOffset.UtcNow);
}
