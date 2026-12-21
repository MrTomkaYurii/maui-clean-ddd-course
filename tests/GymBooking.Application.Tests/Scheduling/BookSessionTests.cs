using GymBooking.Application.Errors;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.LeaveWaitlist;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests.Scheduling;

public sealed class BookSessionTests
{
    private static readonly DateTimeOffset Tuesday18 = TestApp.Monday9.AddDays(1).AddHours(9);

    [Fact]
    public async Task Member_with_a_valid_membership_is_booked()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();
        app.AddMembership(member);

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));

        result.ShouldSucceed();
        result.Value.ShouldBeOfType<BookingOutcome.Booked>();
        session.OccupiedPlaces.ShouldBe(1);
        app.UnitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Member_without_a_membership_is_not_booked()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));

        result.ShouldFailWith("BR-07");
        result.Error.ShouldBe(ApplicationErrors.NoValidMembership);
        session.OccupiedPlaces.ShouldBe(0);
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Member_whose_membership_is_frozen_on_the_session_date_is_not_booked()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();
        var membership = app.AddMembership(member);
        membership.Freeze(DateRange.Create(new DateOnly(2027, 2, 2), new DateOnly(2027, 2, 5)).Value, new DateOnly(2027, 2, 1))
            .ShouldSucceed();

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));

        result.Error.ShouldBe(ApplicationErrors.MembershipFrozenOnDate);
    }

    [Fact]
    public async Task Member_with_no_visits_left_is_not_booked()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();
        var membership = app.AddMembership(member, visits: 1);
        membership.ConsumeVisit(Guid.NewGuid(), new DateOnly(2027, 2, 1)).ShouldSucceed();

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));

        result.Error.ShouldBe(ApplicationErrors.VisitsExhausted);
    }

    [Fact]
    public async Task Unknown_member_is_reported_by_the_gateway()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, Guid.NewGuid()));

        result.Error.ShouldBe(ApplicationErrors.MemberNotFound);
    }

    [Fact]
    public async Task Unknown_session_is_reported()
    {
        using var app = new TestApp();
        var member = app.AddMember();
        app.AddMembership(member);

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(Guid.NewGuid(), member.Id.Value));

        result.Error.ShouldBe(ApplicationErrors.SessionNotFound);
    }

    [Fact]
    public async Task Member_is_put_on_the_waitlist_when_the_session_is_full()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18, capacity: 1);
        var first = app.AddMember("Олена Шевчук", "+380501112233");
        var second = app.AddMember("Марта Бойко", "+380502223344");
        app.AddMembership(first);
        app.AddMembership(second);

        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, first.Id.Value));
        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, second.Id.Value));

        result.Value.ShouldBe(new BookingOutcome.Waitlisted(1));
    }

    [Fact]
    public async Task Member_on_the_waitlist_can_leave_it()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18, capacity: 1);
        var first = app.AddMember("Олена Шевчук", "+380501112233");
        var second = app.AddMember("Марта Бойко", "+380502223344");
        app.AddMembership(first);
        app.AddMembership(second);
        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, first.Id.Value));
        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, second.Id.Value));

        var result = await app.Dispatcher.SendAsync(new LeaveWaitlist(session.Id.Value, second.Id.Value));

        result.ShouldSucceed();
        session.Waitlist.ShouldBeEmpty();
    }

    [Fact]
    public async Task Aggregate_rule_is_returned_unchanged_through_the_scenario()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();
        app.AddMembership(member);
        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, member.Id.Value));

        var again = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));

        again.ShouldFailWith("BR-02");
        app.UnitOfWork.SaveCount.ShouldBe(1);
    }
}
