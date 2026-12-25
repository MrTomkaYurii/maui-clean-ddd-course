using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Application.Membership.PurchaseMembership;

/// <summary>
/// Оформити абонемент. Visits = null означає безлімітний план, StartsBefore = null — без обмеження годин.
/// Псевдонім MembershipAggregate потрібен через CS0118: у цьому файлі ім'я Membership
/// спершу знаходиться як простір імен GymBooking.Application.Membership (лекція 1, розділ 1.20).
/// </summary>
public sealed record PurchaseMembership(
    Guid MemberId,
    string PlanName,
    int? Visits,
    int DurationDays,
    DateOnly StartDate,
    TimeOnly? StartsBefore = null) : ICommand<MembershipId>;

public sealed class PurchaseMembershipValidator : IValidator<PurchaseMembership>
{
    public IEnumerable<Error> Validate(PurchaseMembership request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.MemberId, "клієнта");
    }
}

/// <summary>Правило BR-10 «абонементи клієнта не перетинаються» перевіряє сценарій.</summary>
public sealed class PurchaseMembershipHandler(
    IMemberRepository members,
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork) : ICommandHandler<PurchaseMembership, MembershipId>
{
    public async Task<Result<MembershipId>> HandleAsync(
        PurchaseMembership command, CancellationToken cancellationToken = default)
    {
        var plan = command.Visits is int visits
            ? MembershipPlan.Limited(command.PlanName, visits, command.DurationDays)
            : MembershipPlan.Unlimited(command.PlanName, command.DurationDays);
        if (plan.IsSuccess && command.StartsBefore is TimeOnly time)
        {
            plan = plan.Value.OnlyStartingBefore(time);
        }

        if (plan.IsFailure)
        {
            return plan.Error;
        }

        var memberId = new MemberId(command.MemberId);
        if (await members.GetByIdAsync(memberId, cancellationToken) is null)
        {
            return ApplicationErrors.MemberNotFound;
        }

        var validity = DateRange.StartingOn(command.StartDate, plan.Value.DurationDays);
        if (validity.IsFailure)
        {
            return validity.Error;
        }

        var existing = await memberships.ListForMemberAsync(memberId, cancellationToken);
        if (existing.Any(m => !m.IsExpired && m.Validity.Overlaps(validity.Value)))
        {
            return ApplicationErrors.MembershipsOverlap;
        }

        var membership = MembershipAggregate.Purchase(memberId, plan.Value, command.StartDate);
        memberships.Add(membership);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return membership.Id;
    }
}
