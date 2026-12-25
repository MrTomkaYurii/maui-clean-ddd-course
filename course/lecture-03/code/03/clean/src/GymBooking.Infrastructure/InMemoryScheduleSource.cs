using GymBooking.Application;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Infrastructure;

/// <summary>Адаптер порту: заняття живуть у пам'яті, доки працює застосунок. База з лекції 2 стане на його місце.</summary>
internal sealed class InMemoryScheduleSource : IScheduleSource
{
    private readonly List<ClassSession> _sessions;

    public InMemoryScheduleSource(TimeProvider time)
    {
        var now = time.GetLocalNow();
        var midnight = new DateTimeOffset(now.Date, now.Offset);
        _sessions =
        [
            Schedule("Йога", midnight.AddHours(9), "Великий зал", capacity: 20),
            Schedule("Пілатес", midnight.AddHours(12), "Мала зала", capacity: 12, alreadyBooked: 11),
            Schedule("Стретчинг", midnight.AddHours(19), "Мала зала", capacity: 12, alreadyBooked: 11),
        ];
    }

    public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
        Task.FromResult<IReadOnlyList<ClassSession>>(
            [.. _sessions.Where(s => s.Date == day).OrderBy(s => s.Slot.Start)]);

    public Task<ClassSession?> FindAsync(ClassSessionId id) =>
        Task.FromResult(_sessions.Find(s => s.Id == id));

    // У пам'яті зберігати нічого: сценарій уже змінив той самий об'єкт.
    public Task SaveAsync(ClassSession session) => Task.CompletedTask;

    /// <summary>Навіть показові дані створює модель: інших способів отримати заняття вона не дає.</summary>
    private static ClassSession Schedule(
        string title, DateTimeOffset start, string hallName, int capacity, int alreadyBooked = 0)
    {
        var places = Capacity.Create(capacity).Value;
        var hall = Hall.Add(HallName.Create(hallName).Value, places);
        var trainer = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);
        var slot = TimeSlot.Create(start, TimeSpan.FromHours(1)).Value;
        var yesterday = start.AddDays(-1);   // розклад склали напередодні

        var session = ClassSession.Schedule(
            SessionTitle.Create(title).Value, trainer, hall, slot, places, yesterday).Value;
        for (var i = 0; i < alreadyBooked; i++)
        {
            session.Book(MemberId.New(), yesterday);
        }

        return session;
    }
}
