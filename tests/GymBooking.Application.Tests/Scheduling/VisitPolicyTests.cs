using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.RecordNoShow;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application.Tests.Scheduling;

/// <summary>
/// Наскрізні тести політики P2: команда в контексті Розклад, подія, обробник у контексті
/// Абонементи. Тест бачить лише вхід (команду) і вихід (залишок візитів).
/// </summary>
public sealed class VisitPolicyTests
{
    private static readonly DateTimeOffset Tuesday18 = TestApp.Monday9.AddDays(1).AddHours(9);

    [Fact]
    public async Task Marking_attendance_consumes_a_visit_from_the_membership()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        app.Clock.SetNow(Tuesday18.AddMinutes(10));

        var result = await app.Dispatcher.SendAsync(new MarkAttendance(session.Id.Value, member.Id.Value));

        result.ShouldSucceed();
        membership.RemainingVisits.ShouldBe(9);
        app.UnitOfWork.HandlerErrors.ShouldBeEmpty();
    }

    [Fact]
    public async Task Recording_a_no_show_consumes_a_visit()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        app.Clock.SetNow(Tuesday18.AddHours(2));

        var result = await app.Dispatcher.SendAsync(new RecordNoShow(session.Id.Value, member.Id.Value));

        result.ShouldSucceed();
        session.Bookings.Single().Status.ShouldBe(BookingStatus.NoShow);
        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task Late_cancellation_consumes_a_visit()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        app.Clock.SetNow(Tuesday18.AddHours(-1));

        await app.Dispatcher.SendAsync(new CancelBooking(session.Id.Value, member.Id.Value));

        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task Early_cancellation_does_not_consume_a_visit()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        app.Clock.SetNow(Tuesday18.AddHours(-3));

        await app.Dispatcher.SendAsync(new CancelBooking(session.Id.Value, member.Id.Value));

        membership.RemainingVisits.ShouldBe(10);
    }

    [Fact]
    public async Task Session_cancelled_by_the_studio_does_not_consume_visits()
    {
        using var app = new TestApp();
        var (session, _, membership) = await BookedMember(app);

        await app.Dispatcher.SendAsync(new CancelSession(session.Id.Value, "Тренер захворів"));

        membership.RemainingVisits.ShouldBe(10);
        session.IsCancelled.ShouldBeTrue();
    }

    [Fact]
    public async Task Repeated_delivery_of_the_same_event_consumes_the_visit_once()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        var booking = session.Bookings.Single();
        var marked = new AttendanceMarked(session.Id, booking.Id, member.Id, session.Date, Tuesday18);
        var publisher = app.Services.GetRequiredService<IDomainEventPublisher>();

        (await publisher.PublishAsync([marked])).ShouldBeEmpty();
        (await publisher.PublishAsync([marked])).ShouldBeEmpty();

        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task Handler_failure_is_reported_without_undoing_the_attendance_mark()
    {
        using var app = new TestApp();
        var (session, member, membership) = await BookedMember(app);
        app.Store.Memberships.Remove(membership);
        app.Clock.SetNow(Tuesday18.AddMinutes(10));

        var result = await app.Dispatcher.SendAsync(new MarkAttendance(session.Id.Value, member.Id.Value));

        result.ShouldSucceed();
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Attended);
        app.UnitOfWork.HandlerErrors.ShouldHaveSingleItem().Code.ShouldBe("P2");
    }

    private static async Task<(ClassSession Session, GymBooking.Domain.Membership.Member Member, GymBooking.Domain.Membership.Membership Membership)>
        BookedMember(TestApp app)
    {
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        var member = app.AddMember();
        var membership = app.AddMembership(member);
        var booked = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));
        booked.ShouldSucceed();
        return (session, member, membership);
    }
}
