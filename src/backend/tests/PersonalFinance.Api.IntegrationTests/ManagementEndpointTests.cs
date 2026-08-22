using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
[DoNotParallelize]
public sealed class ManagementEndpointTests
{
    [TestMethod]
    public async Task MemberAccountAndCategoryEndpointsCoverCrudOwnershipAndConflicts()
    {
        // Scenario: an in-process client creates a member, personal account, and category; typed responses expose ownership and hierarchy, while deleting the active owner returns a stable conflict problem.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient();

        var memberResponse = await client.PostAsJsonAsync("/api/v1/cashflow/family-members", new FamilyMemberEndpoints.Request("Owner"));
        var member = await memberResponse.Content.ReadFromJsonAsync<FamilyMemberEndpoints.Response>();
        var secondMember = await (await client.PostAsJsonAsync("/api/v1/cashflow/family-members", new FamilyMemberEndpoints.Request("Joint owner"))).Content.ReadFromJsonAsync<FamilyMemberEndpoints.Response>();
        var accountResponse = await client.PostAsJsonAsync("/api/v1/cashflow/bank-accounts", new BankAccountEndpoints.Request(BankProvider.AbnAmro, "NL91ABNA0417164300", Currency.Eur, [member!.Id]));
        var account = await accountResponse.Content.ReadFromJsonAsync<BankAccountEndpoints.Response>();
        var jointResponse = await client.PutAsJsonAsync($"/api/v1/cashflow/bank-accounts/{account!.Id}", new BankAccountEndpoints.Request(BankProvider.AbnAmro, account.Iban, Currency.Eur, [member.Id, secondMember!.Id]));
        var joint = await jointResponse.Content.ReadFromJsonAsync<BankAccountEndpoints.Response>();
        var accountWithBalance = await client.GetFromJsonAsync<BankAccountEndpoints.Response>($"/api/v1/cashflow/bank-accounts/{account.Id}");
        var duplicate = await client.PostAsJsonAsync("/api/v1/cashflow/bank-accounts", new BankAccountEndpoints.Request(BankProvider.AbnAmro, account.Iban, Currency.Eur, [member.Id]));
        var categoryResponse = await client.PostAsJsonAsync("/api/v1/cashflow/categories", new CategoryEndpoints.Request("Custom", null));
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryEndpoints.Response>();
        var child = await (await client.PostAsJsonAsync("/api/v1/cashflow/categories", new CategoryEndpoints.Request("Child", category!.Id))).Content.ReadFromJsonAsync<CategoryEndpoints.Response>();
        var thirdLevel = await client.PostAsJsonAsync("/api/v1/cashflow/categories", new CategoryEndpoints.Request("Third", child!.Id));
        var protectedSystem = await client.DeleteAsync($"/api/v1/cashflow/categories/{Category.NotCategorizedId}");
        var conflict = await client.DeleteAsync($"/api/v1/cashflow/family-members/{member.Id}");

        Assert.AreEqual(HttpStatusCode.Created, memberResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.Created, accountResponse.StatusCode);
        CollectionAssert.AreEquivalent(new[] { member.Id, secondMember.Id }, joint!.OwnerIds);
        Assert.AreEqual(0m, accountWithBalance!.Balance);
        Assert.AreEqual(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.AreEqual("Custom", category!.Name);
        Assert.AreEqual(HttpStatusCode.BadRequest, thirdLevel.StatusCode);
        Assert.AreEqual(HttpStatusCode.Conflict, protectedSystem.StatusCode);
        Assert.AreEqual(HttpStatusCode.Conflict, conflict.StatusCode);
        var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("DomainRule", problem.GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task MissingAndDisabledOperationsUseConsistentHttpOutcomes()
    {
        // Scenario: a missing member and V1-disabled transaction creation are requested; the API returns 404 and 405 problem details rather than transport or persistence exceptions.
        using var factory = new CashflowApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient();

        var missing = await client.GetAsync($"/api/v1/cashflow/family-members/{Guid.NewGuid()}");
        var disabled = await client.PostAsJsonAsync("/api/v1/cashflow/transactions", new { });

        Assert.AreEqual(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, disabled.StatusCode);
    }
}
