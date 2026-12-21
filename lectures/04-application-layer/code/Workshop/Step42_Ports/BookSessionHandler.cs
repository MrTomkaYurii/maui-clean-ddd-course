using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;

namespace GymBooking.Workshop.Step42_Ports;

/// <summary>Завантажити, змінити, зберегти. Де лежать дані, обробник не знає.</summary>
public sealed class BookSessionHandler(
    IClassSessionRepository sessions,
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    public async Task<Result<BookingOutcome>> HandleAsync(
        Guid sessionId, Guid memberId, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(sessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var member = new MemberId(memberId);
        var owned = await memberships.ListForMemberAsync(member, cancellationToken);
        if (!owned.Any(m => m.CanAttendOn(session.Date)))
        {
            return ApplicationErrors.NoValidMembership;
        }

        var outcome = session.Book(member, time.GetUtcNow());
        if (outcome.IsFailure)
        {
            return outcome.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return outcome.Value;
    }
}
