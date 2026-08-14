using System.Reflection;

namespace PersonalFinance.Domain.Tests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void DomainAssemblyIsAvailableToItsOwningTestProject()
    {
        // Scenario: the Domain test project references its production responsibility; loading the expected assembly proves the test boundary is wired correctly.
        var assembly = Assembly.Load("PersonalFinance.Domain");

        Assert.AreEqual("PersonalFinance.Domain", assembly.GetName().Name);
    }
}
