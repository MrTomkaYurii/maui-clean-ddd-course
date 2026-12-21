using GymBooking.Domain;

namespace GymBooking.Application;

public enum CancellationOutcome { Cancelled, TooLate, BookingNotFound }

/// <summary>Сценарій «скасувати запис клієнта».</summary>
public class CancelBooking(IScheduleSource source, TimeProvider time)
{
    public async Task<CancellationOutcome> ExecuteAsync(long sessionId, string member)
    {
        var session = await source.FindAsync(sessionId);
        if (session is null || !session.Members.Contains(member))
        {
            return CancellationOutcome.BookingNotFound;
        }

        if (!BookingRules.CanCancel(session, time.GetLocalNow().DateTime))
        {
            return CancellationOutcome.TooLate;
        }

        session.Members.Remove(member);
        await source.SaveAsync(session);
        return CancellationOutcome.Cancelled;
    }
}
