using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Common;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.FreezeMembership;

/// <summary>Заморозити абонемент на період з From до To включно (BR-09).</summary>
public sealed record FreezeMembership(Guid MembershipId, DateOnly From, DateOnly To) : ICommand;

public sealed class FreezeMembershipValidator : IValidator<FreezeMembership>
{
    public IEnumerable<Error> Validate(FreezeMembership request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.MembershipId, "абонемент");
    }
}

public sealed class FreezeMembershipHandler(
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<FreezeMembership>
{
    public async Task<Result> HandleAsync(FreezeMembership command, CancellationToken cancellationToken = default)
    {
        var period = DateRange.Create(command.From, command.To);
        if (period.IsFailure)
        {
            return period.Error;
        }

        var membership = await memberships.GetByIdAsync(new MembershipId(command.MembershipId), cancellationToken);
        if (membership is null)
        {
            return ApplicationErrors.MembershipNotFound;
        }

        var result = membership.Freeze(period.Value, time.Today());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
