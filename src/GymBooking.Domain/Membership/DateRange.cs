using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// Період днів від <see cref="Start"/> до <see cref="End"/> включно.
/// Використовується для строку дії абонемента і для заморозки.
/// </summary>
public sealed record DateRange
{
    private DateRange(DateOnly start, DateOnly end)
    {
        Start = start;
        End = end;
    }

    public DateOnly Start { get; }

    public DateOnly End { get; }

    /// <summary>Кількість днів у періоді, включно з обома кінцями.</summary>
    public int Days => End.DayNumber - Start.DayNumber + 1;

    public static DateRange Create(DateOnly start, DateOnly end) =>
        end < start
            ? throw new DomainException("Кінець періоду не може бути раніше за його початок.")
            : new DateRange(start, end);

    public static DateRange StartingOn(DateOnly start, int days) =>
        days < 1
            ? throw new DomainException("Період має тривати щонайменше один день.")
            : new DateRange(start, start.AddDays(days - 1));

    public bool Contains(DateOnly date) => date >= Start && date <= End;

    public bool Overlaps(DateRange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start <= other.End && other.Start <= End;
    }

    /// <summary>Новий період, подовжений на <paramref name="days"/> днів наприкінці.</summary>
    public DateRange ExtendBy(int days) => new(Start, End.AddDays(days));

    public override string ToString() => $"{Start:dd.MM.yyyy}–{End:dd.MM.yyyy}";
}
