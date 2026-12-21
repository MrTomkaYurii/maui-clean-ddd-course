using GymBooking.Domain;

namespace GymBooking.Application.Tests;

/// <summary>Адаптер порту для тестів: рівно одне заняття, яке задає сам тест.</summary>
internal class OneSessionSource(ClassSession session) : IScheduleSource
{
    public int SaveCount { get; private set; }

    public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
        Task.FromResult<IReadOnlyList<ClassSession>>([session]);

    public Task<ClassSession?> FindAsync(long sessionId) =>
        Task.FromResult(sessionId == session.Id ? session : null);

    public Task SaveAsync(ClassSession changed)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>Годинник, який стоїть там, де його поставив тест.</summary>
internal class StoppedClock(DateTime now) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);
}
