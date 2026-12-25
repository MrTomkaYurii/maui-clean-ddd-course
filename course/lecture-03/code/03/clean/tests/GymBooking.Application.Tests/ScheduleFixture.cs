using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests;

/// <summary>Адаптер порту для тестів: рівно одне заняття, яке задає сам тест.</summary>
internal sealed class OneSessionSource(ClassSession session) : IScheduleSource
{
    public int SaveCount { get; private set; }

    public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
        Task.FromResult<IReadOnlyList<ClassSession>>([session]);

    public Task<ClassSession?> FindAsync(ClassSessionId id) =>
        Task.FromResult(id == session.Id ? session : null);

    public Task SaveAsync(ClassSession changed)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>Годинник, який стоїть там, де його поставив тест.</summary>
internal sealed class StoppedClock(DateTimeOffset now) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Studio", now.Offset, "Studio", "Studio");

    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}

/// <summary>Понеділок студії: 18 січня 2027, пілатес о 12:00.</summary>
internal static class Monday
{
    public static DateTimeOffset At(int hour, int minute = 0) =>
        new(2027, 1, 18, hour, minute, 0, TimeSpan.FromHours(2));

    public static ClassSession Pilates(int capacity, params MemberId[] booked)
    {
        var places = Capacity.Create(capacity).Value;
        var session = ClassSession.Schedule(
            SessionTitle.Create("Пілатес").Value,
            Trainer.Add(TrainerName.Create("Ірина Мельник").Value),
            Hall.Add(HallName.Create("Мала зала").Value, places),
            TimeSlot.Create(At(12), TimeSpan.FromHours(1)).Value,
            places, At(8)).Value;
        foreach (var member in booked)
        {
            session.Book(member, At(8));
        }

        return session;
    }
}
