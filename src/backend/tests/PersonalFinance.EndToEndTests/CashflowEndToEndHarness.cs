using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using PersonalFinance.Application.DI;
using PersonalFinance.Infrastructure.DI;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.EndToEndTests;

internal sealed class CashflowEndToEndHarness : IAsyncDisposable
{
    private const string DatabasePrefix = "PersonalFinance_Test_";
    private const string DirectoryPrefix = "PersonalFinance_E2E_";
    private readonly ServiceProvider provider;

    private CashflowEndToEndHarness(ServiceProvider provider, string databaseName, string storageRoot)
    {
        this.provider = provider;
        DatabaseName = databaseName;
        StorageRoot = storageRoot;
    }

    public string DatabaseName { get; }
    public string StorageRoot { get; }
    public IServiceScope CreateScope() => provider.CreateScope();

    public static async Task<CashflowEndToEndHarness> CreateAsync()
    {
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var storageRoot = Path.Combine(Path.GetTempPath(), DirectoryPrefix + Guid.NewGuid().ToString("N"));
        var services = new ServiceCollection();
        services.AddPersonalFinanceApplication();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = $"Server=.\\SQLEXP2022;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True",
            ["Imports:StorageRoot"] = storageRoot
        }).Build();
        services.AddCashflowInfrastructure(configuration);
        services.AddLocalImportFileStorage(configuration);
        var provider = services.BuildServiceProvider(validateScopes: true);
        var harness = new CashflowEndToEndHarness(provider, databaseName, storageRoot);
        using var scope = harness.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.MigrateAsync();
        return harness;
    }

    public async ValueTask DisposeAsync()
    {
        using (var scope = CreateScope())
        {
            if (!DatabaseName.StartsWith(DatabasePrefix, StringComparison.Ordinal)) throw new InvalidOperationException("Refusing to delete an unguarded end-to-end database.");
            await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.EnsureDeletedAsync();
        }
        await provider.DisposeAsync();
        if (Directory.Exists(StorageRoot))
        {
            if (!Path.GetFileName(StorageRoot).StartsWith(DirectoryPrefix, StringComparison.Ordinal)) throw new InvalidOperationException("Refusing to delete an unguarded end-to-end directory.");
            Directory.Delete(StorageRoot, recursive: true);
        }
    }
}
