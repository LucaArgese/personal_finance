using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Infrastructure.Imports;
using PersonalFinance.Infrastructure;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Infrastructure.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<CashflowDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IIdentifierGenerator, GuidIdentifierGenerator>();
        services.AddScoped<BankAccountRepository>();
        services.AddScoped<IBankAccountRepository>(provider => provider.GetRequiredService<BankAccountRepository>());
        services.AddScoped<IFamilyMemberRepository, FamilyMemberRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<TransactionRepository>();
        services.AddScoped<ITransactionRepository>(provider => provider.GetRequiredService<TransactionRepository>());
        services.AddScoped<IInternalTransferRepository, InternalTransferRepository>();
        services.AddScoped<ICashflowReportReader, CashflowReportReader>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ImportBatchRepository>();
        services.AddScoped<IImportBatchRepository>(provider => provider.GetRequiredService<ImportBatchRepository>());
        services.AddScoped<IImportJobOutbox, ImportJobOutbox>();
        services.AddSingleton<IBankStatementParser, AbnAmroCsvStatementParser>();
        services.AddSingleton<IBankStatementParser, BunqCsvStatementParser>();
        services.AddSingleton<IBankStatementParser, RevolutCsvStatementParser>();
        services.AddSingleton<IBankStatementParserResolver, BankStatementParserResolver>();
        return services;
    }

    public static IServiceCollection AddLocalImportFileStorage(this IServiceCollection services, string root)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        services.AddSingleton<IImportFileStore>(new LocalImportFileStore(root));
        return services;
    }
}
