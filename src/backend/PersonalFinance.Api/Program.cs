using Hangfire;
using PersonalFinance.Api.DI;
using PersonalFinance.Api.Endpoints;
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

app.MapApiEndpoints();
app.Run();

public partial class Program;
