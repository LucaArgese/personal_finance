using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class MigrationTests
{
    [TestMethod]
    public async Task CleanDatabaseMigratesWithStableIdempotentCategorySeed()
    {
        // Scenario: a uniquely prefixed SQL Express database starts empty; migrations create both schemas and the complete stable category hierarchy exactly once.
        await using var database = await SqlServerTestDatabase.CreateAsync();

        await database.Context.Database.MigrateAsync();
        var categories = await database.Context.Categories.AsNoTracking().ToArrayAsync();

        Assert.HasCount(33, categories);
        var notCategorized = categories.Single(category => category.Id == Category.NotCategorizedId);
        Assert.IsTrue(notCategorized.IsSystem);
        Assert.AreEqual("Not Categorized", notCategorized.Name);
        Assert.AreEqual(SqlServerTestDatabase.RequiredPrefix, database.DatabaseName[..SqlServerTestDatabase.RequiredPrefix.Length]);

        var ordinary = categories.Single(category => category.Name == "Housing");
        Assert.IsFalse(ordinary.IsSystem);
    }

    [TestMethod]
    public async Task SqlServerRejectsSelfParentingThroughDirectWrite()
    {
        // Scenario: a direct database write bypasses domain rules and makes a seeded category its own parent; the SQL check constraint rejects it.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var categoryId = Guid.Parse("10000000-0000-0000-0000-000000000002");

        var exception = await Assert.ThrowsAsync<Exception>(() => database.Context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [cashflow].[Categories] SET [ParentId] = {categoryId} WHERE [Id] = {categoryId}"));

        StringAssert.Contains(exception.Message, "CK_Categories_NotSelfParent");
    }

    [TestMethod]
    public async Task InitialMigrationCanRollBackAndReapplyCleanly()
    {
        // Scenario: an isolated migrated database rolls back to the empty baseline and upgrades again; the schema and idempotent seed are restored without duplicate data.
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var migrator = database.Context.Database.GetService<IMigrator>();

        await migrator.MigrateAsync(Migration.InitialDatabase);
        await migrator.MigrateAsync();
        var categoryCount = await database.Context.Categories.AsNoTracking().CountAsync();

        Assert.AreEqual(33, categoryCount);
    }
}
