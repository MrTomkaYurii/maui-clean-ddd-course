using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Application.Scheduling.Ports;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.BookSession;

/// <summary>Записати клієнта на заняття або поставити в лист очікування.</summary>
public sealed record BookSession(Guid SessionId, Guid MemberId) : ICommand<BookingOutcome>;

public sealed class BookSessionValidator : IValidator<BookSession>
{
    public IEnumerable<Error> Validate(BookSession request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття")
            .Concat(ValidationErrors.RequireId(request.MemberId, "клієнта"));
    }
}

/// <summary>
/// Правила BR-07 (чинний абонемент) і BR-15 (години плану) належать контексту Абонементи, тому сценарій питає
/// його через порт IMembershipGateway. Правила I1–I3 (місця, дублікати, час) перевіряє
/// сам агрегат у методі Book.
/// </summary>
public sealed class BookSessionHandler(
    IClassSessionRepository sessions,
    IMembershipGateway membershipGateway,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<BookSession, BookingOutcome>
{
    public async Task<Result<BookingOutcome>> HandleAsync(
        BookSession command, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(command.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var memberId = new MemberId(command.MemberId);
        var eligibility = await membershipGateway.CheckEligibilityAsync(
            memberId, session.Date, session.Slot.StartTime, cancellationToken);
        if (!eligibility.CanAttend)
        {
            return eligibility.Reason!.Value.ToError();
        }

        var outcome = session.Book(memberId, time.GetUtcNow());
        if (outcome.IsFailure)
        {
            return outcome.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return outcome.Value;
    }
}
