namespace GymBooking.Lab;

public record SessionInfo(long Id, string Title, TimeOnly StartsAt, int FreePlaces);

/// <summary>Порт: звідки взяти розклад дня.</summary>
public interface IScheduleSource
{
    IReadOnlyList<SessionInfo> GetDay(DateOnly day);

    /// <summary>Повертає null, якщо такого заняття немає.</summary>
    SessionInfo? Find(long sessionId);
}

/// <summary>Код ядра: знає порт і не знає жодного адаптера.</summary>
public class DaySchedule(IScheduleSource source)
{
    public string DescribeFreeSessions(DateOnly day)
    {
        var free = source.GetDay(day)
            .Where(session => session.FreePlaces > 0)
            .OrderBy(session => session.StartsAt)
            .Select(session => $"{session.StartsAt:HH:mm} {session.Title}");
        return string.Join("; ", free);
    }
}
