using Hangfire;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Api.Cashflow;
using PersonalFinance.Api.DI;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.DI;
using PersonalFinance.Domain.Cashflow;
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
