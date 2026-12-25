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

    /// <summary>Година початку за місцевим часом студії.</summary>
    public TimeOnly StartTime => TimeOnly.FromDateTime(Start.DateTime);

    public static Result<TimeSlot> Create(DateTimeOffset start, TimeSpan duration) =>
        duration < MinDuration || duration > MaxDuration
            ? SchedulingErrors.DurationOutOfRange
            : new TimeSlot(start, duration);

    /// <summary>Два слоти перетинаються, якщо одне заняття починається до кінця іншого.</summary>
    public bool Overlaps(TimeSlot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start < other.End && other.Start < End;
    }
}
