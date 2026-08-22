using Microsoft.AspNetCore.Http.Features;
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
}
