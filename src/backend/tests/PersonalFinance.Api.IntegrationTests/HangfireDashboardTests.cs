using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
[DoNotParallelize]
public sealed class HangfireDashboardTests
{
    [TestMethod]
    public async Task DevelopmentHostMapsLocallyProtectedDashboardWithoutStartingWorker()
    {
        // Scenario: the API runs in Development and the test client is not a loopback connection; the mapped dashboard rejects it while job execution remains Engine-owned.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = true });

        var response = await client.GetAsync("/hangfire/");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(factory.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>()
            .Any(service => service.GetType().FullName?.Contains("BackgroundServer", StringComparison.Ordinal) == true));
    }

    [TestMethod]
    public async Task NonDevelopmentHostDoesNotExposeDashboard()
    {
        // Scenario: the API runs outside Development; the monitoring surface must not be mapped without a future explicit authorization design.
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PersonalFinance"] = "Server=.\\SQLEXP2022;Database=PersonalFinance_Test_Dashboard;Trusted_Connection=True;TrustServerCertificate=True"
            }));
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/hangfire/");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}
