using Hangfire;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Api.DI;
using PersonalFinance.Api.ExceptionHandling;
using PersonalFinance.Application.DI;
using PersonalFinance.Infrastructure.DI;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddApiConfiguration(builder.Configuration);
builder.Services.AddApiHangfireDashboard(builder.Configuration);
builder.Services.AddPersonalFinanceApplication();
builder.Services.AddCashflowInfrastructure(builder.Configuration);
builder.Services.AddLocalImportFileStorage(builder.Configuration);
var app = builder.Build();
app.MapOpenApi();
if (app.Environment.IsDevelopment()) app.UseHangfireDashboard("/hangfire");
app.UseApiExceptionHandler();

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
