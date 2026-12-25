using GymBooking.Application.Errors;

namespace GymBooking.Workshop.Step41_Button;

/// <summary>Сценарій UC-03 «Записати клієнта на заняття»: один намір, один метод.</summary>
public sealed class BookSessionHandler(Studio studio, TimeProvider time)
{
    public Result<BookingOutcome> Handle(Guid sessionId, Guid memberId)
    {
        var session = studio.Sessions.Find(s => s.Id.Value == sessionId);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var member = new MemberId(memberId);
        if (!studio.Memberships.Any(m => m.MemberId == member && m.CanAttendOn(session.Date)))
        {
            return ApplicationErrors.NoValidMembership;
        }

        return session.Book(member, time.GetUtcNow());
    }
}
