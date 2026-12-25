namespace GymBooking.Steps.Step27;

/// <summary>Стан запису трьома прапорцями: вісім поєднань, з яких має сенс чотири.</summary>
public class BookingWithFlags
{
    public bool IsCancelled { get; set; }

    public bool IsLate { get; set; }

    public bool HasAttended { get; set; }
}

/// <summary>Правило, прив'язане до справжнього годинника: перевірити межу неможливо.</summary>
public static class LateRuleWithClock
{
    public static bool IsLate(DateTime startsAt) => startsAt - DateTime.Now < TimeSpan.FromHours(2);
}

/// <summary>Те саме правило, але час приходить ззовні.</summary>
public static class LateRule
{
    public static bool IsLate(DateTimeOffset startsAt, DateTimeOffset now) =>
        startsAt - now < TimeSpan.FromHours(2);
}

public class Step27Tests
{
    private static readonly DateTimeOffset Noon = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Flags_allow_nonsense()
    {
        var booking = new BookingWithFlags { IsCancelled = true, HasAttended = true };

        (booking.IsCancelled && booking.HasAttended).ShouldBeTrue();   // скасував і прийшов водночас
    }

    [Theory]
    [InlineData(121, false)]
    [InlineData(120, false)]   // рівно дві години: ще вчасно
    [InlineData(119, true)]
    public void Boundary_is_checked_to_the_minute(int minutesBefore, bool late) =>
        LateRule.IsLate(Noon, Noon.AddMinutes(-minutesBefore)).ShouldBe(late);
}
