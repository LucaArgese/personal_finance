using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Infrastructure.DI;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class CashflowModelTests
{
    [TestMethod]
    public void SqlServerModelUsesOwnedSchemasPrecisionRelationshipsAndConcurrency()
    {
        // Scenario: EF constructs the production SQL Server model; module schemas, monetary precision, relational ownership, duplicate uniqueness, and rowversion tokens are explicit.
        using var context = createContext();
        var model = context.Model;

        Assert.AreEqual("cashflow", entity<FamilyMember>(model).GetSchema());
        Assert.AreEqual("cashflow", entity<Transaction>(model).GetSchema());
        Assert.AreEqual("imports", entity<ImportBatch>(model).GetSchema());
        Assert.AreEqual("imports", entity<ImportJobOutboxRecord>(model).GetSchema());

        var amount = entity<Transaction>(model).FindProperty(nameof(Transaction.ChargedAmount))!;
        Assert.AreEqual(19, amount.GetPrecision());
        Assert.AreEqual(4, amount.GetScale());
        Assert.IsTrue(entity<Transaction>(model).FindProperty("Version")!.IsConcurrencyToken);
        Assert.AreEqual(ValueGenerated.OnAddOrUpdate, entity<Transaction>(model).FindProperty("Version")!.ValueGenerated);

        var owner = entity<BankAccountOwnerRecord>(model);
        Assert.HasCount(2, owner.FindPrimaryKey()!.Properties);
        Assert.HasCount(2, owner.GetForeignKeys());
        Assert.IsTrue(entity<InternalTransfer>(model).GetIndexes().Count(index => index.IsUnique) >= 2);
        Assert.IsTrue(entity<Transaction>(model).GetIndexes().Any(index =>
            index.IsUnique && index.Properties.Any(property => property.Name == nameof(Transaction.DuplicateFingerprint))));
    }

    [TestMethod]
    public void InfrastructureRegistrationProvidesConfiguredSqlServerContext()
    {
        // Scenario: either host calls the Infrastructure DI extension with its connection; a scoped context resolves with the SQL Server provider selected.
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PersonalFinance"] = "Server=.\\SQLEXP2022;Database=PersonalFinance_Test_Registration;Trusted_Connection=True;TrustServerCertificate=True"
        }).Build();
        services.AddCashflowInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<CashflowDbContext>();

        Assert.AreEqual("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
    }

    private static CashflowDbContext createContext()
    {
        var options = new DbContextOptionsBuilder<CashflowDbContext>()
            .UseSqlServer("Server=.\\SQLEXP2022;Database=PersonalFinance_Test_ModelOnly;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new CashflowDbContext(options);
    }

    private static IEntityType entity<TEntity>(IModel model) =>
        model.FindEntityType(typeof(TEntity)) ?? throw new AssertFailedException($"{typeof(TEntity).Name} is not mapped.");
}
