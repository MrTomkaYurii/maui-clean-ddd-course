using GymBooking.Domain;

namespace GymBooking.Application;

public enum BookingOutcome { Booked, NoPlaces, SessionNotFound }

/// <summary>Сценарій «записати клієнта на заняття».</summary>
public class BookSession(IScheduleSource source)
{
    public async Task<BookingOutcome> ExecuteAsync(long sessionId, string member)
    {
        var session = await source.FindAsync(sessionId);
        if (session is null)
        {
            return BookingOutcome.SessionNotFound;
        }

        if (!BookingRules.HasFreePlace(session))
        {
            return BookingOutcome.NoPlaces;
        }

        session.Members.Add(member);
        await source.SaveAsync(session);
        return BookingOutcome.Booked;
    }
}
