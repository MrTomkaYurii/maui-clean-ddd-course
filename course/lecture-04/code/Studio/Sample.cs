namespace Studio;

public sealed record SampleSession(
    string StartTime, string Title, string Details, string BadgeText, int Occupied, int Capacity)
{
    public string TimeRange { get; init; } = "";

    public string Occupancy => $"{Occupied} з {Capacity}";

    public bool IsFull => Occupied == Capacity;
}

public sealed record SampleDay(string DayName, string DayNumber, bool IsSelected = false);

public sealed record SampleAttendee(string Name, string StatusText);

public sealed record SampleWaiting(string PositionText, string Name);

/// <summary>Вигадані дані для верстки. Імена властивостей такі самі, які матимуть справжні.</summary>
public static class Sample
{
    public static string DayHeading { get; } = "Середа, 3 лютого";

    public static SampleDay[] Days { get; } =
    [
        new("пн", "1"), new("вт", "2"), new("ср", "3", IsSelected: true), new("чт", "4"),
        new("пт", "5"), new("сб", "6"), new("нд", "7"), new("пн", "8"), new("вт", "9"),
    ];

    public static SampleSession[] Sessions { get; } =
    [
        new("08:00", "Ранкова йога", "Ірина Мороз, Великий зал", "Вільно: 7 місць", 5, 12),
        new("18:00", "Функціональний тренінг", "Андрій Коваль, Великий зал", "Вільно: 1 місце", 15, 16),
        new("19:30", "Пілатес", "Ірина Мороз, Малий зал", "Повне, у черзі 2", 4, 4)
        {
            TimeRange = "19:30–20:30",
        },
    ];

    public static SampleSession[] NoSessions { get; } = [];

    public static SampleSession Summary { get; } = Sessions[2];

    public static SampleAttendee[] Bookings { get; } =
    [
        new("Олена Шевчук", "Записано"), new("Тарас Кравець", "Записано"),
        new("Марта Бойко", "Записано"), new("Юлія Гнатюк", "Записано"),
    ];

    public static SampleWaiting[] Waitlist { get; } = [new("1", "Соломія Ткач"), new("2", "Назар Дуда")];
}
