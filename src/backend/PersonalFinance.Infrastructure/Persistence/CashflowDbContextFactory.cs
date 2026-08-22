using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class CashflowDbContextFactory : IDesignTimeDbContextFactory<CashflowDbContext>
{
    public CashflowDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CashflowDbContext>()
            .UseSqlServer("Server=.\\SQLEXP2022;Database=PersonalFinance_DesignTime;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new CashflowDbContext(options);
    }
}
