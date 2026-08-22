using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.ExceptionHandling;

internal static class ExceptionHandlingExtensions
{
    public static WebApplication UseApiExceptionHandler(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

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
                Title = status == StatusCodes.Status500InternalServerError ? "An unexpected error occurred." : exception.Message,
                Extensions = { ["code"] = code }
            });
        }));

        return app;
    }
}
