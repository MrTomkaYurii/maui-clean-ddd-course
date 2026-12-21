using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.RecordNoShow;

/// <summary>
/// Зафіксувати неявку вручну (UC-05, альтернатива 2а). Як і для відвідування,
/// візит списує обробник події NoShowRecorded у контексті Абонементи (політика P2).
/// </summary>
public sealed record RecordNoShow(Guid SessionId, Guid MemberId) : ICommand;

public sealed class RecordNoShowValidator : IValidator<RecordNoShow>
{
    public IEnumerable<Error> Validate(RecordNoShow request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття")
            .Concat(ValidationErrors.RequireId(request.MemberId, "клієнта"));
    }
}

public sealed class RecordNoShowHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<RecordNoShow>
{
    public async Task<Result> HandleAsync(RecordNoShow command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.MarkNoShow(new MemberId(command.MemberId), time.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
