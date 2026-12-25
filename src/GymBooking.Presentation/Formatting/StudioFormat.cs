using System.Globalization;

namespace GymBooking.Presentation.Formatting;

/// <summary>
/// Форматування дат і часу для екранів. Час завжди переводиться в пояс студії з TimeProvider:
/// база зберігає моменти в UTC (лекція 5, розділ 5.11), а людина хоче бачити «09:00», а не «07:00».
/// Культура задана явно: застосунок україномовний незалежно від мови системи.
/// </summary>
public static class StudioFormat
{
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("uk-UA");

    public static DateTimeOffset ToStudio(this TimeProvider time, DateTimeOffset moment)
    {
        ArgumentNullException.ThrowIfNull(time);
        return TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone);
    }

    /// <summary>«09:00–10:00».</summary>
    public static string TimeRange(this TimeProvider time, DateTimeOffset start, DateTimeOffset end) =>
        $"{time.ToStudio(start).ToString("HH:mm", Culture)}–{time.ToStudio(end).ToString("HH:mm", Culture)}";

    /// <summary>«понеділок, 1 лютого».</summary>
    public static string LongDay(DateOnly date) => date.ToString("dddd, d MMMM", Culture);

    /// <summary>«1 лют. 2027».</summary>
    public static string ShortDate(DateOnly date) => date.ToString("d MMM yyyy", Culture);

    /// <summary>Скорочена назва дня тижня: «пн».</summary>
    public static string DayOfWeekShort(DateOnly date) => Culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek);

    /// <summary>Правильна форма слова після числа: 1 місце, 2 місця, 5 місць.</summary>
    public static string Plural(int count, string one, string few, string many)
    {
        var lastTwo = Math.Abs(count) % 100;
        var last = lastTwo % 10;
        var word = lastTwo is >= 11 and <= 14 ? many
            : last == 1 ? one
            : last is >= 2 and <= 4 ? few
            : many;
        return $"{count} {word}";
    }
}
