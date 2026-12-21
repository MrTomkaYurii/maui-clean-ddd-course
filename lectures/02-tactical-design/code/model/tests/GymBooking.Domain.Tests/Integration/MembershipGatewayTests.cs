using GymBooking.Domain.Integration;
using GymBooking.Domain.Membership;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Domain.Tests.Integration;

/// <summary>Перекладач між контекстами: Розклад чує «так» або «ні».</summary>
public sealed class MembershipGatewayTests
{
    private static readonly DateOnly Start = new(2027, 1, 15);

    [Fact]
    public void Member_with_valid_membership_can_attend()
    {
        var membership = MembershipAggregate.Purchase(MemberId.New(), MembershipPlan.Limited("8 занять", 8, 30).Value, Start);
        var gateway = new MembershipGateway([membership]);

        gateway.CanAttend(membership.MemberId, new DateOnly(2027, 1, 18)).ShouldBeTrue();
        gateway.CanAttend(membership.MemberId, Start.AddDays(30)).ShouldBeFalse();
        gateway.CanAttend(MemberId.New(), new DateOnly(2027, 1, 18)).ShouldBeFalse();
    }
}
