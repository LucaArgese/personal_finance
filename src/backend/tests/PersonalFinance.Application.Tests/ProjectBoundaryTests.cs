using System.Reflection;

namespace PersonalFinance.Application.Tests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void ApplicationAssemblyIsAvailableToItsOwningTestProject()
    {
        // Scenario: the Application test project references its production responsibility; loading the expected assembly proves the test boundary is wired correctly.
        var assembly = Assembly.Load("PersonalFinance.Application");

        Assert.AreEqual("PersonalFinance.Application", assembly.GetName().Name);
    }
}
