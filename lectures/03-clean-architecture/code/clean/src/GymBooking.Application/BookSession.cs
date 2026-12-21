using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application;

/// <summary>Сценарій «записати клієнта на заняття».</summary>
public sealed class BookSession(IScheduleSource source, TimeProvider time)
{
    public async Task<Result<BookingOutcome>> ExecuteAsync(ClassSessionId sessionId, MemberId memberId)
    {
        var session = await source.FindAsync(sessionId);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var result = session.Book(memberId, time.GetLocalNow());
        if (result.IsSuccess)
        {
            await source.SaveAsync(session);
        }

        return result;
    }
}
