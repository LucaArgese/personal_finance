using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Imports;
using PersonalFinance.Application.Cashflow.Ports;

namespace PersonalFinance.Application.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPersonalFinanceApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<FamilyMemberService>();
        services.AddScoped<BankAccountService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<TransferService>();
        services.AddScoped<ITransferDetector>(provider => provider.GetRequiredService<TransferService>());
        services.AddScoped<ReportService>();
        services.AddScoped<QueueImportService>();
        services.AddScoped<ImportBatchService>();
        services.AddScoped<ProcessImportService>();
        return services;
    }
}
