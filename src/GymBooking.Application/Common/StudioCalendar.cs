namespace GymBooking.Application.Common;

/// <summary>
/// Календар студії поверх TimeProvider. Дата («сьогодні», «заняття 12 лютого») —
/// поняття місцевого часу студії, тож переводимо її з урахуванням часового поясу провайдера.
/// </summary>
public static class StudioCalendar
{
    /// <summary>Сьогоднішня дата за місцевим часом студії.</summary>
    public static DateOnly Today(this TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        return DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    }

    /// <summary>Початок доби вказаної дати за місцевим часом студії.</summary>
    public static DateTimeOffset StartOfDay(this TimeProvider time, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(time);
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, time.LocalTimeZone.GetUtcOffset(local));
    }
}
