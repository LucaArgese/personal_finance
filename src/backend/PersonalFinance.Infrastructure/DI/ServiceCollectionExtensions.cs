using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<CashflowDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<BankAccountRepository>();
        services.AddScoped<IBankAccountRepository>(provider => provider.GetRequiredService<BankAccountRepository>());
        services.AddScoped<IFamilyMemberRepository, FamilyMemberRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<TransactionRepository>();
        services.AddScoped<ITransactionRepository>(provider => provider.GetRequiredService<TransactionRepository>());
        services.AddScoped<IInternalTransferRepository, InternalTransferRepository>();
        services.AddScoped<ICashflowReportReader, CashflowReportReader>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        return services;
    }
}
