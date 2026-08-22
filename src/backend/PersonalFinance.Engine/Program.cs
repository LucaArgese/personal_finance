using Hangfire;
using Hangfire.SqlServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PersonalFinance.Application.DI;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Engine.Imports;
using PersonalFinance.Infrastructure.DI;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddPersonalFinanceApplication();
builder.Services.AddCashflowInfrastructure(builder.Configuration);
builder.Services.AddLocalImportFileStorage(builder.Configuration);
builder.Services.AddScoped<IImportJobSubmitter, HangfireImportJobSubmitter>();
builder.Services.AddScoped<IImportOutboxDispatcher, PersonalFinance.Infrastructure.Persistence.ImportOutboxDispatcher>();
builder.Services.AddHangfire((provider, configuration) => configuration.UseSqlServerStorage(
    provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<PersonalFinance.Infrastructure.Configuration.CashflowPersistenceOptions>>().Value.PersonalFinance,
    new SqlServerStorageOptions
{
    SchemaName = "jobs",
    PrepareSchemaIfNecessary = true
}));
builder.Services.AddHangfireServer(options => options.Queues = ["imports"]);

var host = builder.Build();
RecurringJob.AddOrUpdate<ImportOutboxDispatchJob>(
    "imports-outbox-dispatch",
    "imports",
    job => job.ExecuteAsync(),
    Cron.Minutely,
    new RecurringJobOptions());
await host.RunAsync();

public partial class Program;
