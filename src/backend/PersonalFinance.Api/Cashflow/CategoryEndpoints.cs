using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class CategoryEndpoints
{
    public static RouteGroupBuilder MapCategoryEndpoints(this RouteGroupBuilder group)
    {
        var categories = group.MapGroup("/categories");
        categories.MapPost("/", async (Request request, CategoryService service, CancellationToken token) =>
        {
            var category = await service.CreateAsync(request.Name, request.ParentId, token);
            return Results.Created($"/api/v1/cashflow/categories/{category.Id}", map(category));
        });
        categories.MapGet("/{id:guid}", async (Guid id, CategoryService service, CancellationToken token) => Results.Ok(map(await service.GetAsync(id, token))));
        categories.MapGet("/", async (CategoryService service, CancellationToken token) => Results.Ok((await service.ListAsync(token)).Select(map)));
        categories.MapPut("/{id:guid}", async (Guid id, Request request, CategoryService service, CancellationToken token) => Results.Ok(map(await service.UpdateAsync(id, request.Name, request.ParentId, token))));
        categories.MapPut("/{id:guid}/active", async (Guid id, ActiveRequest request, CategoryService service, CancellationToken token) => { await service.SetActiveAsync(id, request.Active, token); return Results.Ok(map(await service.GetAsync(id, token))); });
        categories.MapDelete("/{id:guid}", async (Guid id, CategoryService service, CancellationToken token) => { await service.DeleteAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(Category category) => new(category.Id, category.Name, category.ParentId, category.IsActive, category.IsSystem);
    public sealed record Request(string Name, Guid? ParentId);
    public sealed record ActiveRequest(bool Active);
    public sealed record Response(Guid Id, string Name, Guid? ParentId, bool IsActive, bool IsSystem);
}
