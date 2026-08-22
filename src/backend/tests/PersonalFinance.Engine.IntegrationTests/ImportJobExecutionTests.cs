using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.DI;
using PersonalFinance.Application.Imports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Engine.Imports;
using PersonalFinance.Infrastructure.DI;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Engine.IntegrationTests;

[TestClass]
[DoNotParallelize]
public sealed class ImportJobExecutionTests
{
    [TestMethod]
    public async Task EngineAdapterProcessesAndToleratesRepeatedDelivery()
    {
        // Scenario: the real Engine adapter receives only a queued batch ID, completes a valid import, and a duplicate delivery observes completed durable state without duplicating transactions.
        await using var harness = await EngineHarness.CreateAsync();
        var batchId = await harness.QueueAsync("Date,Amount,Currency,Account,Description,Transaction ID\n2026-08-01,-10.00,EUR,NL91ABNA0417164300,Example,E-1");

        await harness.ExecuteAsync(batchId);
        await harness.ExecuteAsync(batchId);
        var batch = await BoundedPolling.WaitAsync(() => harness.GetBatchAsync(batchId), item => item.Status == ImportBatchStatus.Completed, TimeSpan.FromSeconds(2));

        Assert.AreEqual(1, batch.ValidRows);
        Assert.AreEqual(1, await harness.TransactionCountAsync());
    }

    [TestMethod]
    public async Task EngineAdapterRequeuesExactlyTwoRetriesAndRetainsFailedFile()
    {
        // Scenario: an unrecognized CSV fails on the initial call and two retry calls; durable attempt history reaches exactly three, final state remains failed, and the retained file can be intentionally deleted with its batch.
        await using var harness = await EngineHarness.CreateAsync();
        var batchId = await harness.QueueAsync("unknown,headers\n1,2");

        for (var execution = 0; execution < 3; execution++) await Assert.ThrowsAsync<InvalidDataException>(() => harness.ExecuteAsync(batchId));
        var failed = await BoundedPolling.WaitAsync(() => harness.GetBatchAsync(batchId), item => item.Status == ImportBatchStatus.Failed && item.Attempts.Count == 3, TimeSpan.FromSeconds(2));

        Assert.HasCount(3, failed.Attempts);
        Assert.HasCount(1, Directory.GetFiles(harness.StorageRoot));
        await harness.DeleteBatchAsync(batchId);
        Assert.IsEmpty(Directory.GetFiles(harness.StorageRoot));
    }

    private sealed class EngineHarness : IAsyncDisposable
    {
        private const string DatabasePrefix = "PersonalFinance_Test_";
        private readonly ServiceProvider provider;
        private readonly string databaseName;
        private readonly Guid accountId;

        private EngineHarness(ServiceProvider provider, string databaseName, string storageRoot, Guid accountId)
        {
            this.provider = provider; this.databaseName = databaseName; StorageRoot = storageRoot; this.accountId = accountId;
        }

        public string StorageRoot { get; }

        public static async Task<EngineHarness> CreateAsync()
        {
            var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
            var root = Path.Combine(Path.GetTempPath(), "PersonalFinance_EngineTest_" + Guid.NewGuid().ToString("N"));
            var services = new ServiceCollection();
            services.AddPersonalFinanceApplication();
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PersonalFinance"] = $"Server=.\\SQLEXP2022;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True",
                ["Imports:StorageRoot"] = root
            }).Build();
            services.AddCashflowInfrastructure(configuration);
            services.AddLocalImportFileStorage(configuration);
            services.AddScoped<ImportJob>();
            var provider = services.BuildServiceProvider(validateScopes: true);
            using var scope = provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.MigrateAsync();
            var member = await scope.ServiceProvider.GetRequiredService<FamilyMemberService>().CreateAsync("Owner", CancellationToken.None);
            var account = await scope.ServiceProvider.GetRequiredService<BankAccountService>().CreateAsync(BankProvider.Bunq, "NL91ABNA0417164300", Currency.Eur, [member.Id], CancellationToken.None);
            return new EngineHarness(provider, databaseName, root, account.Id);
        }

        public async Task<Guid> QueueAsync(string csv)
        {
            using var scope = provider.CreateScope();
            await using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
            return await scope.ServiceProvider.GetRequiredService<QueueImportService>().QueueAsync(accountId, "statement.csv", content, CancellationToken.None);
        }

        public async Task ExecuteAsync(Guid batchId)
        {
            using var scope = provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ImportJob>().ExecuteAsync(batchId);
        }

        public async Task<ImportBatch> GetBatchAsync(Guid id)
        {
            using var scope = provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ImportBatchService>().GetAsync(id, CancellationToken.None);
        }

        public async Task<int> TransactionCountAsync()
        {
            using var scope = provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Transactions.CountAsync();
        }

        public async Task DeleteBatchAsync(Guid id)
        {
            using var scope = provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ImportBatchService>().DeleteAsync(id, CancellationToken.None);
        }

        public async ValueTask DisposeAsync()
        {
            using (var scope = provider.CreateScope())
            {
                if (!databaseName.StartsWith(DatabasePrefix, StringComparison.Ordinal)) throw new InvalidOperationException("Refusing to delete an unguarded Engine database.");
                await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.EnsureDeletedAsync();
            }
            await provider.DisposeAsync();
            if (Directory.Exists(StorageRoot) && Path.GetFileName(StorageRoot).StartsWith("PersonalFinance_EngineTest_", StringComparison.Ordinal)) Directory.Delete(StorageRoot, true);
        }
    }
}
