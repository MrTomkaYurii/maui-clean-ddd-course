using GymBooking.Domain.SharedKernel;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

public class MembershipTests
{
    private static readonly DateOnly LastDay = new(2027, 1, 31);

    [Fact]
    public void Membership_covers_its_last_day() =>
        With(visitsLeft: 3).Covers(LastDay).ShouldBeTrue();

    [Fact]
    public void Membership_does_not_cover_the_day_after() =>
        With(visitsLeft: 3).Covers(LastDay.AddDays(1)).ShouldBeFalse();

    [Fact]
    public void Used_up_membership_covers_nothing() =>
        With(visitsLeft: 0).Covers(LastDay).ShouldBeFalse();

    [Fact]
    public void Unlimited_membership_needs_no_visits() =>
        With(visitsLeft: null).Covers(LastDay).ShouldBeTrue();

    private static Membership.Membership With(int? visitsLeft) => new()
    {
        MemberId = new MemberId(1),
        ValidTo = LastDay,
        VisitsLeft = visitsLeft,
    };
}
