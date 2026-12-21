using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.CancelSession;

/// <summary>Скасувати заняття студією (BR-11). Записи закриваються без списання візитів.</summary>
public sealed record CancelSession(Guid SessionId, string Reason) : ICommand;

public sealed class CancelSessionValidator : IValidator<CancelSession>
{
    public IEnumerable<Error> Validate(CancelSession request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття");
    }
}

public sealed class CancelSessionHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<CancelSession>
{
    public async Task<Result> HandleAsync(CancelSession command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.Cancel(command.Reason, time.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
