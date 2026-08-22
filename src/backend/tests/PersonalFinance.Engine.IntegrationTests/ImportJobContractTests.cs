using Hangfire;
using PersonalFinance.Engine.Imports;

namespace PersonalFinance.Engine.IntegrationTests;

[TestClass]
public sealed class ImportJobContractTests
{
    [TestMethod]
    public void ImportJobUsesDedicatedQueueStableIdAndThreeTotalExecutions()
    {
        // Scenario: Hangfire reflects the import adapter; its only serialized argument is the stable batch ID, it runs on imports, and two retries plus the initial call yield three total executions.
        var method = typeof(ImportJob).GetMethod(nameof(ImportJob.ExecuteAsync))!;
        var retry = method.GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true).Cast<AutomaticRetryAttribute>().Single();
        var queue = method.GetCustomAttributes(typeof(QueueAttribute), inherit: true).Cast<QueueAttribute>().Single();

        Assert.HasCount(1, method.GetParameters());
        Assert.AreEqual(typeof(Guid), method.GetParameters()[0].ParameterType);
        Assert.AreEqual(2, retry.Attempts);
        Assert.AreEqual(AttemptsExceededAction.Fail, retry.OnAttemptsExceeded);
        Assert.AreEqual("imports", queue.Queue);
    }

    [TestMethod]
    public void OutboxDispatcherJobDoesNotRetryInsideHangfire()
    {
        // Scenario: the recurring dispatcher owns durable retry state in SQL; Hangfire does not add a second retry policy around one polling pass.
        var method = typeof(ImportOutboxDispatchJob).GetMethod(nameof(ImportOutboxDispatchJob.ExecuteAsync))!;
        var retry = method.GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true).Cast<AutomaticRetryAttribute>().Single();
        var queue = method.GetCustomAttributes(typeof(QueueAttribute), inherit: true).Cast<QueueAttribute>().Single();

        Assert.AreEqual(0, retry.Attempts);
        Assert.AreEqual("imports", queue.Queue);
    }
}
