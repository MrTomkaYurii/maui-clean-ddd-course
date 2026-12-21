using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Common;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Application.Membership.GetMemberMemberships;

/// <summary>Абонементи клієнта зі станом на сьогодні.</summary>
public sealed record GetMemberMemberships(Guid MemberId) : IQuery<IReadOnlyList<MembershipDto>>;

public enum MembershipStatus
{
    Upcoming,
    Active,
    Frozen,
    Exhausted,
    Expired,
}

public sealed record MembershipDto(
    Guid Id,
    string PlanName,
    int? TotalVisits,
    int? RemainingVisits,
    DateOnly ValidFrom,
    DateOnly ValidTo,
    DateOnly? FrozenFrom,
    DateOnly? FrozenTo,
    MembershipStatus Status,
    TimeOnly? StartsBefore = null);

public sealed class GetMemberMembershipsValidator : IValidator<GetMemberMemberships>
{
    public IEnumerable<Error> Validate(GetMemberMemberships request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.MemberId, "клієнта");
    }
}

public sealed class GetMemberMembershipsHandler(
    IMemberRepository members,
    IMembershipRepository memberships,
    TimeProvider time) : IQueryHandler<GetMemberMemberships, IReadOnlyList<MembershipDto>>
{
    public async Task<Result<IReadOnlyList<MembershipDto>>> HandleAsync(
        GetMemberMemberships query, CancellationToken cancellationToken = default)
    {
        var memberId = new MemberId(query.MemberId);
        if (await members.GetByIdAsync(memberId, cancellationToken) is null)
        {
            return ApplicationErrors.MemberNotFound;
        }

        var today = time.Today();
        IReadOnlyList<MembershipDto> rows = (await memberships.ListForMemberAsync(memberId, cancellationToken))
            .OrderByDescending(m => m.Validity.Start)
            .Select(m => ToDto(m, today))
            .ToList();
        return Result.Success(rows);
    }

    private static MembershipDto ToDto(MembershipAggregate m, DateOnly today) => new(
        m.Id.Value,
        m.Plan.Name,
        m.Plan.Visits,
        m.RemainingVisits,
        m.Validity.Start,
        m.Validity.End,
        m.FreezePeriod?.Start,
        m.FreezePeriod?.End,
        StatusOf(m, today),
        m.Plan.StartsBefore);

    /// <summary>Порядок перевірок відповідає рисунку 3.13: збережений стан Expired важить найбільше.</summary>
    private static MembershipStatus StatusOf(MembershipAggregate m, DateOnly today) =>
        m.IsExpired || today > m.Validity.End ? MembershipStatus.Expired
        : m.IsExhausted ? MembershipStatus.Exhausted
        : today < m.Validity.Start ? MembershipStatus.Upcoming
        : m.IsFrozenOn(today) ? MembershipStatus.Frozen
        : MembershipStatus.Active;
}
