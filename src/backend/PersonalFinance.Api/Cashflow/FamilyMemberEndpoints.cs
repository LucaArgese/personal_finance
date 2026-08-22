using PersonalFinance.Application.Cashflow;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Api.Cashflow;

public static class FamilyMemberEndpoints
{
    public static RouteGroupBuilder MapFamilyMemberEndpoints(this RouteGroupBuilder group)
    {
        var members = group.MapGroup("/family-members");
        members.MapPost("/", async (Request request, FamilyMemberService service, CancellationToken token) =>
        {
            var member = await service.CreateAsync(request.DisplayName, token);
            return Results.Created($"/api/v1/cashflow/family-members/{member.Id}", map(member));
        });
        members.MapGet("/{id:guid}", async (Guid id, FamilyMemberService service, CancellationToken token) => Results.Ok(map(await service.GetAsync(id, token))));
        members.MapGet("/", async (FamilyMemberService service, CancellationToken token) => Results.Ok((await service.ListAsync(token)).Select(map)));
        members.MapPut("/{id:guid}", async (Guid id, Request request, FamilyMemberService service, CancellationToken token) => { await service.UpdateAsync(id, request.DisplayName, token); return Results.Ok(map(await service.GetAsync(id, token))); });
        members.MapDelete("/{id:guid}", async (Guid id, FamilyMemberService service, CancellationToken token) => { await service.DeleteAsync(id, token); return Results.NoContent(); });
        return group;
    }

    private static Response map(FamilyMember member) => new(member.Id, member.DisplayName);
    public sealed record Request(string DisplayName);
    public sealed record Response(Guid Id, string DisplayName);
}
