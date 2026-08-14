using System.Reflection;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void InfrastructureAssemblyIsAvailableToItsOwningTestProject()
    {
        // Scenario: the Infrastructure integration project references its production responsibility; loading the expected assembly proves the test boundary is wired correctly.
        var assembly = Assembly.Load("PersonalFinance.Infrastructure");

        Assert.AreEqual("PersonalFinance.Infrastructure", assembly.GetName().Name);
    }
}
