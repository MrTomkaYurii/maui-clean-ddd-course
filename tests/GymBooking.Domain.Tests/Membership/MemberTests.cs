using GymBooking.Domain.Membership;
using GymBooking.Domain.Membership.Events;

namespace GymBooking.Domain.Tests.Membership;

public sealed class MemberTests
{
    [Theory]
    [InlineData("+380671234567")]
    [InlineData("067 123-45-67")]
    [InlineData("(067) 1234567")]
    [InlineData("380671234567")]
    public void Phone_number_is_normalized(string input) =>
        PhoneNumber.Of(input).Value.ShouldBe("+380671234567");

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("+48601234567")]
    public void Invalid_phone_number_is_rejected(string input) =>
        Should.Throw<DomainException>(() => PhoneNumber.Of(input));

    [Fact]
    public void Registration_raises_MemberRegistered()
    {
        var now = new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2));

        var member = Member.Register(PersonName.Of("Олена Коваль"), PhoneNumber.Of("0671234567"), now);

        member.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MemberRegistered>().MemberId.ShouldBe(member.Id);
    }

    [Fact]
    public void Members_are_compared_by_identity()
    {
        var now = DateTimeOffset.UnixEpoch;
        var first = Member.Register(PersonName.Of("Олена Коваль"), PhoneNumber.Of("0671234567"), now);
        var second = Member.Register(PersonName.Of("Олена Коваль"), PhoneNumber.Of("0671234567"), now);

        first.ShouldNotBe(second);
        first.ShouldBe(first);
    }
}
