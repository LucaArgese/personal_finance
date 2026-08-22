using PersonalFinance.Api.Cashflow;

namespace PersonalFinance.Api.Endpoints;

internal static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapCashflowEndpoints();
        return endpoints;
    }
}
