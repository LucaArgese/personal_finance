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
var connectionString = builder.Configuration.GetConnectionString("PersonalFinance");
var storageRoot = builder.Configuration["Imports:StorageRoot"];
if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("ConnectionStrings:PersonalFinance is required.");
if (string.IsNullOrWhiteSpace(storageRoot)) throw new InvalidOperationException("Imports:StorageRoot is required.");

builder.Services.AddPersonalFinanceApplication();
builder.Services.AddCashflowInfrastructure(connectionString);
builder.Services.AddLocalImportFileStorage(storageRoot);
builder.Services.AddScoped<IImportJobSubmitter, HangfireImportJobSubmitter>();
builder.Services.AddScoped<IImportOutboxDispatcher, PersonalFinance.Infrastructure.Persistence.ImportOutboxDispatcher>();
builder.Services.AddHangfire(configuration => configuration.UseSqlServerStorage(connectionString, new SqlServerStorageOptions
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
