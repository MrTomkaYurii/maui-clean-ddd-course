using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.CheckVisitAllowance;

/// <summary>
/// Опублікований запит контексту Абонементи: чи дозволяє абонемент клієнта візит у дату й годину.
/// Відповідь сформульована мовою Абонементів; інші контексти перекладають її самі.
/// </summary>
public sealed record CheckVisitAllowance(MemberId MemberId, DateOnly VisitDate, TimeOnly StartTime) : IQuery<VisitAllowance>;

public enum VisitAllowance
{
    Allowed,
    MemberNotFound,
    NoValidMembership,
    Frozen,
    VisitsExhausted,
    OutsidePlanHours,
}

public sealed class CheckVisitAllowanceHandler(IMemberRepository members, IMembershipRepository memberships)
    : IQueryHandler<CheckVisitAllowance, VisitAllowance>
{
    public async Task<Result<VisitAllowance>> HandleAsync(
        CheckVisitAllowance query, CancellationToken cancellationToken = default)
    {
        if (await members.GetByIdAsync(query.MemberId, cancellationToken) is null)
        {
            return VisitAllowance.MemberNotFound;
        }

        var all = await memberships.ListForMemberAsync(query.MemberId, cancellationToken);
        if (all.Any(m => m.CanAttendAt(query.VisitDate, query.StartTime)))
        {
            return VisitAllowance.Allowed;
        }

        // Причина відмови: від найзагальнішої до найконкретнішої.
        var valid = all.Where(m => m.IsValidOn(query.VisitDate)).ToList();
        if (valid.Count == 0)
        {
            return VisitAllowance.NoValidMembership;
        }

        // Абонемент підходить на цю дату, але не на цю годину (BR-15).
        if (valid.Any(m => m.CanAttendOn(query.VisitDate)))
        {
            return VisitAllowance.OutsidePlanHours;
        }

        return valid.All(m => m.IsFrozenOn(query.VisitDate)) ? VisitAllowance.Frozen : VisitAllowance.VisitsExhausted;
    }
}
