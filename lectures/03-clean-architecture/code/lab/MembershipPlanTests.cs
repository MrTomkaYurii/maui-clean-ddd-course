namespace GymBooking.Lab;

public class MembershipPlanTests
{
    private static readonly DateOnly Monday = new(2027, 1, 18);
    private static readonly DateOnly EndOfMonth = new(2027, 1, 31);

    [Theory]
    [InlineData(9, true)]
    [InlineData(19, false)]
    public void Morning_plan_opens_only_the_morning(int hour, bool expected)
    {
        MembershipPlan plan = new MorningPlan(EndOfMonth);

        plan.Allows(new Visit(Monday, new TimeOnly(hour, 0))).ShouldBe(expected);
    }

    [Fact]
    public void Visit_pack_ends_with_the_last_visit() =>
        new VisitPackPlan(EndOfMonth, VisitsLeft: 0).Allows(new Visit(Monday, new TimeOnly(9, 0))).ShouldBeFalse();
}
