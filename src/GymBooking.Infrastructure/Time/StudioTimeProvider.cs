namespace GymBooking.Infrastructure.Time;

/// <summary>
/// Годинник студії: поточний момент береться із системи, а часовий пояс завжди київський,
/// незалежно від налаштувань телефона. Адміністратор у відрядженні має бачити розклад
/// за часом студії, а не за часом готелю (лекція 5, розділ 5.11).
/// </summary>
public sealed class StudioTimeProvider(TimeZoneInfo studioZone) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = studioZone ?? throw new ArgumentNullException(nameof(studioZone));
}

/// <summary>Пошук київського поясу в базі поясів платформи.</summary>
public static class StudioTimeZone
{
    /// <summary>
    /// Нове ім'я поясу з 2022 року — Europe/Kyiv. Старіші бази поясів (зокрема на старих Android)
    /// знають лише Europe/Kiev, а Windows без ICU — лише власний ідентифікатор FLE Standard Time.
    /// </summary>
    private static readonly string[] Candidates = ["Europe/Kyiv", "Europe/Kiev", "FLE Standard Time"];

    public static TimeZoneInfo Resolve()
    {
        foreach (var id in Candidates)
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            {
                return zone;
            }
        }

        throw new TimeZoneNotFoundException("На пристрої немає бази часових поясів з київським поясом.");
    }
}
