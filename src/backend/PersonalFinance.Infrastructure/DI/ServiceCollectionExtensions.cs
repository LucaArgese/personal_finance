using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<CashflowDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
