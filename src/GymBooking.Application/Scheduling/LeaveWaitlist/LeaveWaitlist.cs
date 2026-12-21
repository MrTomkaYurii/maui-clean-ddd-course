using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.LeaveWaitlist;

/// <summary>
/// Прибрати клієнта з листа очікування (UC-04, альтернатива 2а). Наслідків для
/// абонемента немає, тому агрегат не публікує жодної події.
/// </summary>
public sealed record LeaveWaitlist(Guid SessionId, Guid MemberId) : ICommand;

public sealed class LeaveWaitlistValidator : IValidator<LeaveWaitlist>
{
    public IEnumerable<Error> Validate(LeaveWaitlist request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття")
            .Concat(ValidationErrors.RequireId(request.MemberId, "клієнта"));
    }
}

public sealed class LeaveWaitlistHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork) : ICommandHandler<LeaveWaitlist>
{
    public async Task<Result> HandleAsync(LeaveWaitlist command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.LeaveWaitlist(new MemberId(command.MemberId));
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
