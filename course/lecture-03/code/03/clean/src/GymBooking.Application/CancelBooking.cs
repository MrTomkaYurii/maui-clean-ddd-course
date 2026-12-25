using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application;

public enum CancellationOutcome { InTime, Late }

/// <summary>Сценарій «скасувати запис клієнта».</summary>
public sealed class CancelBooking(IScheduleSource source, TimeProvider time)
{
    public async Task<Result<CancellationOutcome>> ExecuteAsync(ClassSessionId sessionId, MemberId memberId)
    {
        var session = await source.FindAsync(sessionId);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var now = time.GetLocalNow();
        var result = session.CancelBooking(memberId, now);
        if (result.IsFailure)
        {
            return result.Error;
        }

        await source.SaveAsync(session);
        return session.IsLateCancellationAt(now) ? CancellationOutcome.Late : CancellationOutcome.InTime;
    }
}
