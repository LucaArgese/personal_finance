using System.Reflection;

namespace PersonalFinance.Api.IntegrationTests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void ApiAssemblyIsAvailableToItsOwningTestProject()
    {
        // Scenario: the API integration project references its production responsibility; loading the expected assembly proves the test boundary is wired correctly.
        var assembly = Assembly.Load("PersonalFinance.Api");

        Assert.AreEqual("PersonalFinance.Api", assembly.GetName().Name);
    }
}
