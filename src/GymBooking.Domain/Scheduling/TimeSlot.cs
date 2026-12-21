using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Слот часу заняття: початок у місцевому часі студії і тривалість.
/// Кінець не зберігається, а обчислюється, тому слот не може стати суперечливим.
/// </summary>
public sealed record TimeSlot
{
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    private TimeSlot(DateTimeOffset start, TimeSpan duration)
    {
        Start = start;
        Duration = duration;
    }

    public DateTimeOffset Start { get; }

    public TimeSpan Duration { get; }

    public DateTimeOffset End => Start + Duration;

    /// <summary>Дата заняття за місцевим часом студії (з урахуванням зсуву в <see cref="Start"/>).</summary>
    public DateOnly Date => DateOnly.FromDateTime(Start.DateTime);

    public static TimeSlot Create(DateTimeOffset start, TimeSpan duration)
    {
        if (duration < MinDuration || duration > MaxDuration)
        {
            throw new DomainException(
                $"Тривалість заняття має бути від {MinDuration.TotalMinutes} хв до {MaxDuration.TotalHours} год.");
        }

        return new TimeSlot(start, duration);
    }

    /// <summary>Два слоти перетинаються, якщо одне заняття починається до кінця іншого.</summary>
    public bool Overlaps(TimeSlot other) => Start < other.End && other.Start < End;
}
