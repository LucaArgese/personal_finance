using System.Net;
using System.Net.Http.Json;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
[DoNotParallelize]
public sealed class ImportAndReportEndpointTests
{
    [TestMethod]
    public async Task UploadReturnsAcceptedStatusResourceAndQueuedBatchCannotBeDeleted()
    {
        // Scenario: a valid CSV is uploaded for an existing account; the API returns 202 with a stable status URI, exposes queued counters, and rejects deletion before failure.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient();
        var accountId = await createAccount(client);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("Date,Amount,Currency,Account,Description\n2026-08-01,1,EUR,NL91ABNA0417164300,Example"u8.ToArray()), "file", "statement.csv");

        var accepted = await client.PostAsync($"/api/v1/cashflow/imports?accountId={accountId}", form);
        var queued = await accepted.Content.ReadFromJsonAsync<ImportEndpoints.QueuedResponse>();
        var status = await client.GetFromJsonAsync<ImportEndpoints.Response>(queued!.StatusLocation);
        var deletion = await client.DeleteAsync(queued.StatusLocation);

        Assert.AreEqual(HttpStatusCode.Accepted, accepted.StatusCode);
        Assert.AreEqual(ImportBatchStatus.Queued, status!.Status);
        Assert.AreEqual(0, status.TotalRows);
        Assert.AreEqual(HttpStatusCode.Conflict, deletion.StatusCode);
    }

    [TestMethod]
    public async Task InvalidUploadAndEmptyReportsReturnTransportSafeResults()
    {
        // Scenario: a non-CSV upload is rejected at the transport/application boundary and report endpoints on a new account return currency-safe empty data.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient();
        var accountId = await createAccount(client);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("not csv"u8.ToArray()), "file", "statement.txt");

        var invalid = await client.PostAsync($"/api/v1/cashflow/imports?accountId={accountId}", form);
        var totals = await client.GetFromJsonAsync<CashflowReportPoint[]>($"/api/v1/cashflow/reports/cash-flow?grouping=Month&accountId={accountId}");
        var balances = await client.GetFromJsonAsync<Dictionary<Guid, decimal>>($"/api/v1/cashflow/reports/account-balances?accountId={accountId}");

        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.IsEmpty(totals!);
        Assert.AreEqual(0m, balances![accountId]);
    }

    private static async Task<Guid> createAccount(HttpClient client)
    {
        var member = await (await client.PostAsJsonAsync("/api/v1/cashflow/family-members", new FamilyMemberEndpoints.Request("Owner"))).Content.ReadFromJsonAsync<FamilyMemberEndpoints.Response>();
        var account = await (await client.PostAsJsonAsync("/api/v1/cashflow/bank-accounts", new BankAccountEndpoints.Request(BankProvider.AbnAmro, "NL91ABNA0417164300", Currency.Eur, [member!.Id]))).Content.ReadFromJsonAsync<BankAccountEndpoints.Response>();
        return account!.Id;
    }
}
