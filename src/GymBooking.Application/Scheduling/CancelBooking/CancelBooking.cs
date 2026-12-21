using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.CancelBooking;

/// <summary>Скасувати запис клієнта. Пізнє скасування і переведення з листа очікування робить агрегат.</summary>
public sealed record CancelBooking(Guid SessionId, Guid MemberId) : ICommand;

public sealed class CancelBookingValidator : IValidator<CancelBooking>
{
    public IEnumerable<Error> Validate(CancelBooking request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття")
            .Concat(ValidationErrors.RequireId(request.MemberId, "клієнта"));
    }
}

public sealed class CancelBookingHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<CancelBooking>
{
    public async Task<Result> HandleAsync(CancelBooking command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.CancelBooking(new MemberId(command.MemberId), time.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
