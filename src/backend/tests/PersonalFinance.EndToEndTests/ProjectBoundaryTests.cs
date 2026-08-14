using System.Reflection;

namespace PersonalFinance.EndToEndTests;

[TestClass]
public sealed class ProjectBoundaryTests
{
    [TestMethod]
    public void CompositionRootAssembliesAreAvailableToEndToEndTests()
    {
        // Scenario: end-to-end tests span both independently runnable hosts; loading both expected assemblies proves those test dependencies are wired correctly.
        var apiAssembly = Assembly.Load("PersonalFinance.Api");
        var engineAssembly = Assembly.Load("PersonalFinance.Engine");

        Assert.AreEqual("PersonalFinance.Api", apiAssembly.GetName().Name);
        Assert.AreEqual("PersonalFinance.Engine", engineAssembly.GetName().Name);
    }
}
