using GymBooking.Domain.Integration;
using GymBooking.Domain.SharedKernel;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

public class MembershipGatewayTests
{
    private static readonly DateOnly Monday = new(2027, 1, 18);

    private readonly MembershipGateway _gateway = new(
    [
        new() { MemberId = new(1), ValidTo = new(2027, 1, 31), VisitsLeft = 5 },
        new() { MemberId = new(2), ValidTo = new(2027, 1, 10), VisitsLeft = 5 },
        new() { MemberId = new(3), ValidTo = new(2027, 1, 31), VisitsLeft = 0 },
        new() { MemberId = new(2), ValidTo = new(2027, 2, 10), VisitsLeft = null },
    ]);

    [Theory]
    [InlineData(1, true)]   // чинний, візити є
    [InlineData(2, true)]   // старий минув, але є новий безлімітний
    [InlineData(3, false)]  // візити вичерпано
    [InlineData(4, false)]  // абонемента ніколи не було
    public void Answer_is_yes_or_no(long memberId, bool expected) =>
        _gateway.CanAttend(new MemberId(memberId), Monday).ShouldBe(expected);
}
