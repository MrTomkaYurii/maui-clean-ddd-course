// Крок 1.5. Порт належить ядру, адаптерів може бути скільки завгодно.
namespace Basics.Step15;

public record SessionInfo(long Id, string Title, TimeOnly StartsAt, int FreePlaces);

// ---- ядро: порт і код, який ним користується ----
public interface IScheduleSource
{
    IReadOnlyList<SessionInfo> GetDay(DateOnly day);
}

public class DaySchedule(IScheduleSource source)
{
    public string Describe(DateOnly day)
    {
        var free = source.GetDay(day).Where(s => s.FreePlaces > 0).OrderBy(s => s.StartsAt);
        return string.Join("; ", free.Select(s => $"{s.StartsAt:HH:mm} {s.Title}"));
    }
}

// ---- зовні: адаптер 1, дані в пам'яті ----
public class InMemoryScheduleSource : IScheduleSource
{
    public IReadOnlyList<SessionInfo> GetDay(DateOnly day) =>
    [
        new(3, "Стретчинг", new TimeOnly(19, 0), 12),
        new(1, "Йога", new TimeOnly(9, 0), 5),
        new(2, "Пілатес", new TimeOnly(12, 0), 0),
    ];
}

// ---- зовні: адаптер 2, заглушка для тесту ----
public class EmptyScheduleSource : IScheduleSource
{
    public IReadOnlyList<SessionInfo> GetDay(DateOnly day) => [];
}

public static class Demo
{
    public static void Run()
    {
        var day = new DateOnly(2027, 1, 18);
        Check.That(new DaySchedule(new InMemoryScheduleSource()).Describe(day) == "09:00 Йога; 19:00 Стретчинг",
            "вільні заняття за часом");
        Check.That(new DaySchedule(new EmptyScheduleSource()).Describe(day) == "", "порожній день не ламає код");
    }
}
