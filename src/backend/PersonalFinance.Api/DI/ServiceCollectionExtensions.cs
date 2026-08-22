using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using PersonalFinance.Api.Configuration;

namespace PersonalFinance.Api.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ImportUploadOptions>()
            .Bind(configuration.GetSection(ImportUploadOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<FormOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<ImportUploadOptions>>(
                (form, imports) => form.MultipartBodyLengthLimit = imports.Value.MaxUploadBytes);

        return services;
    }

    public static IServiceCollection AddApiHangfireDashboard(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<HangfireDashboardStorageOptions>()
            .Bind(configuration.GetSection(HangfireDashboardStorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHangfire((provider, hangfire) => hangfire.UseSqlServerStorage(
            provider.GetRequiredService<IOptions<HangfireDashboardStorageOptions>>().Value.PersonalFinance,
            new SqlServerStorageOptions
            {
                SchemaName = "jobs",
                PrepareSchemaIfNecessary = false,
                TryAutoDetectSchemaDependentOptions = false
            }));

        return services;
    }
}
