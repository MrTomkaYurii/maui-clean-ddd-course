namespace GymBooking.Lab;

/// <summary>Адаптер для показу: три заняття в пам'яті.</summary>
public class InMemoryScheduleSource : IScheduleSource
{
    private readonly List<SessionInfo> _sessions =
    [
        new(3, "Стретчинг", new TimeOnly(19, 0), 12),
        new(1, "Йога", new TimeOnly(9, 0), 5),
        new(2, "Пілатес", new TimeOnly(12, 0), 0),
    ];

    public IReadOnlyList<SessionInfo> GetDay(DateOnly day) => _sessions;

    public SessionInfo? Find(long sessionId) => _sessions.Find(session => session.Id == sessionId);
}

/// <summary>Адаптер для тесту: вихідний день.</summary>
public class EmptyScheduleSource : IScheduleSource
{
    public IReadOnlyList<SessionInfo> GetDay(DateOnly day) => [];

    public SessionInfo? Find(long sessionId) => null;
}
