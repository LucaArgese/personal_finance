using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.DI;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Infrastructure.DI;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("PersonalFinance");
var storageRoot = builder.Configuration["Imports:StorageRoot"];
var maxUploadBytes = builder.Configuration.GetValue<long?>("Imports:MaxUploadBytes") ?? 10 * 1024 * 1024;
if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("ConnectionStrings:PersonalFinance is required.");
if (string.IsNullOrWhiteSpace(storageRoot)) throw new InvalidOperationException("Imports:StorageRoot is required.");
if (maxUploadBytes is < 1 or > 100 * 1024 * 1024) throw new InvalidOperationException("Imports:MaxUploadBytes must be between 1 byte and 100 MiB.");

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = maxUploadBytes);
builder.Services.AddPersonalFinanceApplication();
builder.Services.AddCashflowInfrastructure(connectionString);
builder.Services.AddLocalImportFileStorage(storageRoot);
var app = builder.Build();
app.MapOpenApi();
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()!.Error;
    var (status, code) = exception switch
    {
        ApplicationRuleException application => (application.Code switch
        {
            ApplicationErrorCode.Validation => StatusCodes.Status400BadRequest,
            ApplicationErrorCode.NotFound => StatusCodes.Status404NotFound,
            ApplicationErrorCode.Disabled => StatusCodes.Status405MethodNotAllowed,
            _ => StatusCodes.Status409Conflict
        }, application.Code.ToString()),
        DomainRuleException => (StatusCodes.Status409Conflict, "DomainRule"),
        _ => (StatusCodes.Status500InternalServerError, "Unexpected")
    };
    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(new ProblemDetails
    {
        Status = status,
        Title = status == 500 ? "An unexpected error occurred." : exception.Message,
        Extensions = { ["code"] = code }
    });
}));

var cashflow = app.MapGroup("/api/v1/cashflow");
cashflow.WithDescription("Cash Flow V1 household-finance operation. Refer to response status and problem-details metadata for supported outcomes.");
cashflow.MapFamilyMemberEndpoints();
cashflow.MapBankAccountEndpoints();
cashflow.MapCategoryEndpoints();
cashflow.MapTransactionEndpoints();
cashflow.MapImportEndpoints();
cashflow.MapReportEndpoints();
app.Run();

public partial class Program;
