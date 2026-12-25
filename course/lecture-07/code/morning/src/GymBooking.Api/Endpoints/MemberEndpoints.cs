using GymBooking.Api.Auth;
using GymBooking.Api.Http;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.GetMemberProfile;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Endpoints;

public sealed record RegisterMemberRequest(string Name, string Phone);

/// <param name="StartsBefore">З'явився у версії 1.1. Телефон із версією 1.0 його не надсилає: без обмеження годин.</param>
public sealed record PurchaseRequest(
    string PlanName, int? Visits, int DurationDays, DateOnly StartDate, TimeOnly? StartsBefore = null);

public sealed record FreezeRequest(DateOnly From, DateOnly To);

public static class MemberEndpoints
{
    public static void MapMembers(this RouteGroupBuilder api)
    {
        // Телефони клієнтів бачить лише адміністратор, тому політика стоїть на всій групі.
        var admin = api.MapGroup("").RequireAuthorization(StudioRoles.Admin).WithTags("Клієнти");
        admin.MapGet("/members", SearchAsync).WithSummary("Знайти клієнта за ім'ям або телефоном");
        admin.MapPost("/members", RegisterAsync).WithSummary("Зареєструвати клієнта");
        admin.MapGet("/members/{id:guid}", ProfileAsync).WithName("GetMember").WithSummary("Картка клієнта");
        admin.MapGet("/members/{id:guid}/memberships", MembershipsAsync).WithSummary("Абонементи клієнта");
        admin.MapPost("/members/{id:guid}/memberships", PurchaseAsync).WithSummary("Продати абонемент");
        admin.MapPost("/memberships/{id:guid}/freeze", FreezeAsync).WithSummary("Заморозити абонемент");
    }

    private static async Task<Results<Ok<IReadOnlyList<MemberSummaryDto>>, ProblemHttpResult>> SearchAsync(
        IDispatcher dispatcher, CancellationToken cancellationToken,
        string? term = null, int limit = SearchMembersValidator.DefaultLimit) =>
        (await dispatcher.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(
            new SearchMembers(term, limit), cancellationToken)).ToHttp();

    private static async Task<Results<CreatedAtRoute<CreatedId>, ProblemHttpResult>> RegisterAsync(
        RegisterMemberRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync<RegisterMember, MemberId>(
            new RegisterMember(request.Name, request.Phone), cancellationToken);
        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(new CreatedId(result.Value.Value), "GetMember", new { id = result.Value.Value })
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<MemberProfileDto>, ProblemHttpResult>> ProfileAsync(
        Guid id, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.QueryAsync<GetMemberProfile, MemberProfileDto>(new GetMemberProfile(id), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<IReadOnlyList<MembershipDto>>, ProblemHttpResult>> MembershipsAsync(
        Guid id, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.QueryAsync<GetMemberMemberships, IReadOnlyList<MembershipDto>>(
            new GetMemberMemberships(id), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<CreatedId>, ProblemHttpResult>> PurchaseAsync(
        Guid id, PurchaseRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(
                id, request.PlanName, request.Visits, request.DurationDays, request.StartDate, request.StartsBefore),
            cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(new CreatedId(result.Value.Value)) : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> FreezeAsync(
        Guid id, FreezeRequest request, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.SendAsync(new FreezeMembership(id, request.From, request.To), cancellationToken)).ToHttp();
}
