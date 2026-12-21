namespace GymBooking.Application.Tests.Fakes;

/// <summary>
/// Годинник, що стоїть на місці, доки тест сам його не пересуне. Студія працює за київським
/// зимовим часом (UTC+2), щоб у тестах дати й години збігалися з тим, що бачить адміністратор.
/// </summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private static readonly TimeZoneInfo Studio =
        TimeZoneInfo.CreateCustomTimeZone("Studio", TimeSpan.FromHours(2), "Studio", "Studio");

    public DateTimeOffset Now { get; private set; } = now;

    public override TimeZoneInfo LocalTimeZone => Studio;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

    public void Advance(TimeSpan by) => Now += by;

    public void SetNow(DateTimeOffset value) => Now = value;
}
