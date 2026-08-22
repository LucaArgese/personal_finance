using Microsoft.EntityFrameworkCore;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.IntegrationTests;

internal sealed class SqlServerTestDatabase : IAsyncDisposable
{
    public const string RequiredPrefix = "PersonalFinance_Test_";

    private SqlServerTestDatabase(string databaseName, CashflowDbContext context)
    {
        DatabaseName = databaseName;
        Context = context;
    }

    public string DatabaseName { get; }
    public CashflowDbContext Context { get; }

    public static async Task<SqlServerTestDatabase> CreateAsync(CancellationToken cancellationToken = default)
    {
        var databaseName = $"{RequiredPrefix}{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<CashflowDbContext>()
            .UseSqlServer($"Server=.\\SQLEXP2022;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        var context = new CashflowDbContext(options);
        await context.Database.MigrateAsync(cancellationToken);
        return new SqlServerTestDatabase(databaseName, context);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!DatabaseName.StartsWith(RequiredPrefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Refusing to delete a database without the required test prefix.");
            }

            await Context.Database.EnsureDeletedAsync();
        }
        finally
        {
            await Context.DisposeAsync();
        }
    }
}
