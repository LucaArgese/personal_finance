namespace PersonalFinance.Api.Cashflow;

internal static class CashflowEndpoints
{
    public static RouteGroupBuilder MapCashflowEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var cashflow = endpoints.MapGroup("/api/v1/cashflow")
            .WithDescription("Cash Flow V1 household-finance operation. Refer to response status and problem-details metadata for supported outcomes.");
        cashflow.MapFamilyMemberEndpoints();
        cashflow.MapBankAccountEndpoints();
        cashflow.MapCategoryEndpoints();
        cashflow.MapTransactionEndpoints();
        cashflow.MapImportEndpoints();
        cashflow.MapReportEndpoints();
        return cashflow;
    }
}
