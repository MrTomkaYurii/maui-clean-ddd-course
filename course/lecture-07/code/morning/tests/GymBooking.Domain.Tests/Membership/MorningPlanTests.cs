using GymBooking.Domain.Membership;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Domain.Tests.Membership;

/// <summary>Ранковий план (BR-15): заняття має початися до 12:00. Межа перевіряється з обох боків.</summary>
public sealed class MorningPlanTests
{
    private static readonly DateOnly Feb1 = new(2027, 2, 1);
    private static readonly TimeOnly Noon = new(12, 0);

    private static MembershipPlan Morning() =>
        MembershipPlan.Limited("Ранковий", 8, 30).Value.OnlyStartingBefore(Noon).Value;

    [Theory]
    [InlineData(9, 0, true)]
    [InlineData(11, 59, true)]
    [InlineData(12, 0, false)]
    [InlineData(19, 0, false)]
    public void Morning_plan_allows_only_sessions_that_start_before_noon(int hour, int minute, bool allowed)
    {
        Morning().AllowsStartAt(new TimeOnly(hour, minute)).ShouldBe(allowed);
    }

    [Fact]
    public void Plan_without_a_limit_allows_any_hour()
    {
        MembershipPlan.Unlimited("Безліміт", 30).Value.AllowsStartAt(new TimeOnly(23, 59)).ShouldBeTrue();
    }

    [Fact]
    public void Limit_at_the_start_of_the_day_makes_no_sense()
    {
        MembershipPlan.Limited("Ранковий", 8, 30).Value.OnlyStartingBefore(TimeOnly.MinValue)
            .ShouldFailWith("Membership.PlanTime");
    }

    [Fact]
    public void Two_plans_that_differ_only_in_hours_are_not_equal()
    {
        Morning().ShouldNotBe(MembershipPlan.Limited("Ранковий", 8, 30).Value);
        Morning().ShouldBe(Morning());
    }

    [Fact]
    public void Evening_visit_is_not_taken_from_a_morning_membership()
    {
        var membership = MembershipAggregate.Purchase(MemberId.New(), Morning(), Feb1);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1, new TimeOnly(19, 0)).ShouldFailWith("BR-15");
        membership.RemainingVisits.ShouldBe(8);
    }

    [Fact]
    public void Visit_with_an_unknown_hour_is_checked_by_date_only()
    {
        var membership = MembershipAggregate.Purchase(MemberId.New(), Morning(), Feb1);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1, startTime: null).ShouldSucceed();
        membership.RemainingVisits.ShouldBe(7);
    }
}
