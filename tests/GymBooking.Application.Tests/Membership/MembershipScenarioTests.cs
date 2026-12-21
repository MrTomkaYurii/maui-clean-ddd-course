using GymBooking.Application.Errors;
using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Domain.Membership;

namespace GymBooking.Application.Tests.Membership;

public sealed class MembershipScenarioTests
{
    [Fact]
    public async Task Member_is_registered_with_normalized_phone()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.SendAsync<RegisterMember, MemberId>(
            new RegisterMember("Ігор Мельник", "067 123 45 67"));

        result.ShouldSucceed();
        app.Store.Members.ShouldHaveSingleItem().Phone.Value.ShouldBe("+380671234567");
    }

    [Fact]
    public async Task Second_member_with_the_same_phone_is_rejected()
    {
        using var app = new TestApp();
        app.AddMember(phone: "+380671234567");

        var result = await app.Dispatcher.SendAsync<RegisterMember, MemberId>(
            new RegisterMember("Інший Клієнт", "+38 (067) 123-45-67"));

        result.ShouldFailWith("BR-13");
        app.Store.Members.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Membership_is_purchased_for_an_existing_member()
    {
        using var app = new TestApp();
        var member = app.AddMember();

        var result = await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(member.Id.Value, "Стандарт", 8, 30, new DateOnly(2027, 2, 1)));

        result.ShouldSucceed();
        var membership = app.Store.Memberships.ShouldHaveSingleItem();
        membership.RemainingVisits.ShouldBe(8);
        membership.Validity.End.ShouldBe(new DateOnly(2027, 3, 2));
    }

    [Fact]
    public async Task Overlapping_membership_is_rejected()
    {
        using var app = new TestApp();
        var member = app.AddMember();
        app.AddMembership(member, start: new DateOnly(2027, 2, 1));

        var result = await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(member.Id.Value, "Безліміт", null, 30, new DateOnly(2027, 2, 20)));

        result.ShouldFailWith("BR-10");
    }

    [Fact]
    public async Task Membership_starting_after_the_previous_one_ends_is_allowed()
    {
        using var app = new TestApp();
        var member = app.AddMember();
        app.AddMembership(member, start: new DateOnly(2027, 2, 1));

        var result = await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(member.Id.Value, "Безліміт", null, 30, new DateOnly(2027, 3, 3)));

        result.ShouldSucceed();
    }

    [Fact]
    public async Task Plan_rule_comes_from_the_value_object()
    {
        using var app = new TestApp();
        var member = app.AddMember();

        var result = await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(member.Id.Value, "Стандарт", 0, 30, new DateOnly(2027, 2, 1)));

        result.ShouldFailWith("Membership.PlanVisits");
    }

    [Fact]
    public async Task Membership_for_unknown_member_is_rejected()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(Guid.NewGuid(), "Стандарт", 8, 30, new DateOnly(2027, 2, 1)));

        result.Error.ShouldBe(ApplicationErrors.MemberNotFound);
    }

    [Fact]
    public async Task Freezing_extends_the_membership_and_shows_in_the_list()
    {
        using var app = new TestApp();
        var member = app.AddMember();
        var membership = app.AddMembership(member);

        var frozen = await app.Dispatcher.SendAsync(
            new FreezeMembership(membership.Id.Value, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7)));
        var list = await app.Dispatcher.QueryAsync<GetMemberMemberships, IReadOnlyList<MembershipDto>>(
            new GetMemberMemberships(member.Id.Value));

        frozen.ShouldSucceed();
        var row = list.Value.ShouldHaveSingleItem();
        row.Status.ShouldBe(MembershipStatus.Frozen);
        row.ValidTo.ShouldBe(new DateOnly(2027, 3, 9));
        row.FrozenFrom.ShouldBe(new DateOnly(2027, 2, 1));
    }

    [Fact]
    public async Task Membership_list_shows_upcoming_and_exhausted_states()
    {
        using var app = new TestApp();
        var member = app.AddMember();
        var used = app.AddMembership(member, visits: 1, start: new DateOnly(2027, 1, 20));
        used.ConsumeVisit(Guid.NewGuid(), new DateOnly(2027, 1, 25)).ShouldSucceed();
        app.AddMembership(member, start: new DateOnly(2027, 3, 1));

        var list = await app.Dispatcher.QueryAsync<GetMemberMemberships, IReadOnlyList<MembershipDto>>(
            new GetMemberMemberships(member.Id.Value));

        list.Value.Select(m => m.Status).ShouldBe([MembershipStatus.Upcoming, MembershipStatus.Exhausted]);
    }
}
