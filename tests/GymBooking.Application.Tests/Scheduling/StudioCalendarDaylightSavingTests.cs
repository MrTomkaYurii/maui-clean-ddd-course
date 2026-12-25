using GymBooking.Application.Common;

namespace GymBooking.Application.Tests.Scheduling;

/// <summary>
/// Межі доби в часі студії навколо переходу на літній час (лекція 5, розділ 5.11). Пояс задає TimeProvider,
/// а не налаштування пристрою: телефон адміністратора може бути у відрядженні в іншому поясі.
/// Правила побудовано вручну за київським зразком (остання неділя березня 03:00 → +3,
/// остання неділя жовтня 04:00 → +2), щоб тест не залежав від бази поясів операційної системи.
/// </summary>
public sealed class StudioCalendarDaylightSavingTests
{
    private static readonly TimeZoneInfo KyivLike = TimeZoneInfo.CreateCustomTimeZone(
        "Studio/Kyiv", TimeSpan.FromHours(2), "Studio", "Studio",
        "Studio summer",
        [TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 4, 0, 0), 10, 5, DayOfWeek.Sunday))]);

    [Fact]
    public void Day_of_the_spring_transition_starts_in_winter_time_and_the_next_one_in_summer_time()
    {
        var time = new ZoneTimeProvider(KyivLike, new DateTimeOffset(2027, 3, 28, 12, 0, 0, TimeSpan.Zero));

        time.StartOfDay(new DateOnly(2027, 3, 28)).ShouldBe(new DateTimeOffset(2027, 3, 28, 0, 0, 0, TimeSpan.FromHours(2)));
        time.StartOfDay(new DateOnly(2027, 3, 29)).ShouldBe(new DateTimeOffset(2027, 3, 29, 0, 0, 0, TimeSpan.FromHours(3)));

        // Доба переходу коротша: 23 години.
        (time.StartOfDay(new DateOnly(2027, 3, 29)) - time.StartOfDay(new DateOnly(2027, 3, 28)))
            .ShouldBe(TimeSpan.FromHours(23));
    }

    [Fact]
    public void Today_follows_studio_time_not_utc()
    {
        // 21:30 UTC 28 березня — це вже 00:30 29 березня за літнім часом студії.
        var time = new ZoneTimeProvider(KyivLike, new DateTimeOffset(2027, 3, 28, 21, 30, 0, TimeSpan.Zero));

        time.Today().ShouldBe(new DateOnly(2027, 3, 29));
    }

    [Fact]
    public void Autumn_transition_day_lasts_25_hours()
    {
        var time = new ZoneTimeProvider(KyivLike, new DateTimeOffset(2027, 10, 31, 12, 0, 0, TimeSpan.Zero));

        (time.StartOfDay(new DateOnly(2027, 11, 1)) - time.StartOfDay(new DateOnly(2027, 10, 31)))
            .ShouldBe(TimeSpan.FromHours(25));
    }

    private sealed class ZoneTimeProvider(TimeZoneInfo zone, DateTimeOffset utcNow) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone;

        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
