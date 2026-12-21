using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.MarkAttendance;

/// <summary>
/// Відмітити, що клієнт прийшов. Списання візиту тут не відбувається: його робить
/// обробник події AttendanceMarked у контексті Абонементи (політика P2).
/// </summary>
public sealed record MarkAttendance(Guid SessionId, Guid MemberId) : ICommand;

public sealed class MarkAttendanceValidator : IValidator<MarkAttendance>
{
    public IEnumerable<Error> Validate(MarkAttendance request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття")
            .Concat(ValidationErrors.RequireId(request.MemberId, "клієнта"));
    }
}

public sealed class MarkAttendanceHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<MarkAttendance>
{
    public async Task<Result> HandleAsync(MarkAttendance command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.MarkAttendance(new MemberId(command.MemberId), time.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
