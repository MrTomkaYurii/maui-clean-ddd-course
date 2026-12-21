namespace GymBooking.Infrastructure.Tests;

/// <summary>Годинник, що стоїть на місці. Студія працює за зимовим київським часом (UTC+2).</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private static readonly TimeZoneInfo Studio =
        TimeZoneInfo.CreateCustomTimeZone("Studio", TimeSpan.FromHours(2), "Studio", "Studio");

    public DateTimeOffset Now { get; private set; } = now;

    public override TimeZoneInfo LocalTimeZone => Studio;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

    public void Advance(TimeSpan by) => Now += by;
}
