using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Api.IntegrationTests;

internal sealed class CashflowApiFactory : WebApplicationFactory<Program>
{
    private const string RequiredPrefix = "PersonalFinance_Test_";
    private readonly string databaseName = RequiredPrefix + Guid.NewGuid().ToString("N");
    private readonly string storageRoot = Path.Combine(Path.GetTempPath(), "PersonalFinance_ApiTest_" + Guid.NewGuid().ToString("N"));
    private bool initialized;
    private bool cleaned;
    public string StorageRoot => storageRoot;

    public CashflowApiFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__PersonalFinance", $"Server=.\\SQLEXP2022;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True");
        Environment.SetEnvironmentVariable("Imports__StorageRoot", storageRoot);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = $"Server=.\\SQLEXP2022;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True",
            ["Imports:StorageRoot"] = storageRoot
        }));
    }

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(storageRoot);
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.MigrateAsync();
        initialized = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && initialized && !cleaned)
        {
            cleaned = true;
            using var scope = Services.CreateScope();
            if (!databaseName.StartsWith(RequiredPrefix, StringComparison.Ordinal)) throw new InvalidOperationException("Refusing to delete an unguarded API test database.");
            scope.ServiceProvider.GetRequiredService<CashflowDbContext>().Database.EnsureDeleted();
            if (Directory.Exists(storageRoot) && Path.GetFileName(storageRoot).StartsWith("PersonalFinance_ApiTest_", StringComparison.Ordinal)) Directory.Delete(storageRoot, true);
        }
        Environment.SetEnvironmentVariable("ConnectionStrings__PersonalFinance", null);
        Environment.SetEnvironmentVariable("Imports__StorageRoot", null);
        base.Dispose(disposing);
    }
}
