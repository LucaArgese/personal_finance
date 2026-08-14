using System.Reflection;

namespace PersonalFinance.Engine.IntegrationTests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void EngineAssemblyIsAvailableToItsOwningTestProject()
    {
        // Scenario: the Engine integration project references its production responsibility; loading the expected assembly proves the test boundary is wired correctly.
        var assembly = Assembly.Load("PersonalFinance.Engine");

        Assert.AreEqual("PersonalFinance.Engine", assembly.GetName().Name);
    }
}
