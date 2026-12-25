namespace GymBooking.Lab;

public class DayScheduleTests
{
    private static readonly DateOnly Monday = new(2027, 1, 18);

    [Fact]
    public void Shows_only_free_sessions_in_order_of_time() =>
        new DaySchedule(new InMemoryScheduleSource()).DescribeFreeSessions(Monday)
            .ShouldBe("09:00 Йога; 19:00 Стретчинг");

    [Fact]
    public void Day_off_is_not_an_error() =>
        new DaySchedule(new EmptyScheduleSource()).DescribeFreeSessions(Monday).ShouldBe("");
}
