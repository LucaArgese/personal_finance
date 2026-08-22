using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PersonalFinance.Api.Configuration;
using PersonalFinance.Infrastructure.Configuration;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
public sealed class ConfigurationValidationTests
{
    [TestMethod]
    public void MissingConnectionStringPreventsApiStartup()
    {
        // Scenario: no sensitive database configuration is supplied; startup validation must stop the API before it can accept requests.
        using var factory = createFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = string.Empty
        });

        Assert.ThrowsExactly<OptionsValidationException>(() => factory.CreateClient());
    }

    [TestMethod]
    public void InvalidUploadLimitPreventsApiStartup()
    {
        // Scenario: an operator configures an upload limit beyond the supported safety ceiling; startup validation must reject the host.
        using var factory = createFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = "Server=.\\SQLEXP2022;Database=PersonalFinance_Test_Configuration;Trusted_Connection=True;TrustServerCertificate=True",
            ["Imports:MaxUploadBytes"] = "104857601"
        });

        Assert.ThrowsExactly<OptionsValidationException>(() => factory.CreateClient());
    }

    [TestMethod]
    public void MissingStorageRootPreventsApiStartup()
    {
        // Scenario: the infrastructure file-store location resolves to an empty value; startup validation must stop the API before storage is used.
        using var factory = createFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = "Server=.\\SQLEXP2022;Database=PersonalFinance_Test_Configuration;Trusted_Connection=True;TrustServerCertificate=True",
            ["Imports:StorageRoot"] = string.Empty
        });

        Assert.ThrowsExactly<OptionsValidationException>(() => factory.CreateClient());
    }

    [TestMethod]
    public void CommittedNonSensitiveDefaultsBindAtStartup()
    {
        // Scenario: only the sensitive connection string is supplied externally; portable import defaults must bind from appsettings.json and allow startup.
        using var factory = createFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = "Server=.\\SQLEXP2022;Database=PersonalFinance_Test_Configuration;Trusted_Connection=True;TrustServerCertificate=True"
        });
        using var client = factory.CreateClient();

        Assert.AreEqual(ImportUploadOptions.DefaultMaxUploadBytes, factory.Services.GetRequiredService<IOptions<ImportUploadOptions>>().Value.MaxUploadBytes);
        Assert.AreEqual("data/imports", factory.Services.GetRequiredService<IOptions<ImportFileStorageOptions>>().Value.StorageRoot);
    }

    private static WebApplicationFactory<Program> createFactory(IReadOnlyDictionary<string, string?> values) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(values)));
}
