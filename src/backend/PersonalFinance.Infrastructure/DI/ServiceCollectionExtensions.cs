using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Infrastructure.Imports;
using PersonalFinance.Infrastructure;
using PersonalFinance.Infrastructure.Configuration;
using PersonalFinance.Infrastructure.Persistence;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;

namespace PersonalFinance.Infrastructure.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<CashflowPersistenceOptions>()
            .Bind(configuration.GetSection(CashflowPersistenceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddDbContext<CashflowDbContext>((provider, options) =>
            options.UseSqlServer(provider.GetRequiredService<IOptions<CashflowPersistenceOptions>>().Value.PersonalFinance));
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

    public static IServiceCollection AddLocalImportFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<ImportFileStorageOptions>()
            .Bind(configuration.GetSection(ImportFileStorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IImportFileStore>(provider =>
            new LocalImportFileStore(provider.GetRequiredService<IOptions<ImportFileStorageOptions>>().Value.StorageRoot));
        return services;
    }
}
