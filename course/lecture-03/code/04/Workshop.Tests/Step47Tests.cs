using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Workshop.Step47_Events;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Workshop.Tests;

public sealed class Step47Tests
{
    private static readonly DateTimeOffset Noon = TestApp.Monday9.AddHours(3);

    [Fact]
    public async Task Listener_hears_only_its_own_event()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Noon);
        session.Book(MemberId.New(), app.Clock.GetUtcNow());
        var heard = new List<string>();
        var publisher = new TinyPublisher();
        publisher.Subscribe<MemberBooked>(_ => { heard.Add("запис"); return Task.CompletedTask; });
        publisher.Subscribe<AttendanceMarked>(_ => { heard.Add("відмітка"); return Task.CompletedTask; });

        await publisher.PublishAsync(session.DomainEvents);

        heard.ShouldBe(["запис"]);
    }

    [Fact]
    public async Task Publishing_before_saving_consumes_a_visit_for_a_lost_mark()
    {
        using var app = new TestApp();
        var (session, membership) = await BookedSession(app);
        var booking = session.Bookings.Single();
        session.ClearDomainEvents();
        session.MarkAttendance(booking.MemberId, Noon.AddMinutes(5));
        var publisher = new TinyPublisher();
        publisher.Subscribe<AttendanceMarked>(e =>
        {
            membership.ConsumeVisit(e.BookingId.Value, e.SessionDate);
            return Task.CompletedTask;
        });
        var hasty = new HastyUnitOfWork(
            publisher, () => session.DomainEvents, () => throw new IOException("Немає місця на диску."));

        await Should.ThrowAsync<IOException>(() => hasty.SaveChangesAsync());

        // Відмітка на диск не потрапила, а візит уже списано.
        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task Unmarked_booking_becomes_a_no_show_after_24_hours_and_costs_a_visit()
    {
        using var app = new TestApp();
        var (session, membership) = await BookedSession(app);
        app.Clock.SetNow(session.Slot.End.AddHours(24));

        var recorded = await Overdue(app).HandleAsync(new RecordOverdueNoShows());

        recorded.Value.ShouldBe(1);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.NoShow);
        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task A_minute_earlier_nothing_happens()
    {
        using var app = new TestApp();
        var (session, membership) = await BookedSession(app);
        app.Clock.SetNow(session.Slot.End.AddHours(24).AddMinutes(-1));

        var recorded = await Overdue(app).HandleAsync(new RecordOverdueNoShows());

        recorded.Value.ShouldBe(0);
        membership.RemainingVisits.ShouldBe(10);
    }

    [Fact]
    public async Task Second_run_finds_nothing_new()
    {
        using var app = new TestApp();
        var (session, membership) = await BookedSession(app);
        app.Clock.SetNow(session.Slot.End.AddDays(2));
        await Overdue(app).HandleAsync(new RecordOverdueNoShows());

        var again = await Overdue(app).HandleAsync(new RecordOverdueNoShows());

        again.Value.ShouldBe(0);
        membership.RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public async Task Attended_booking_is_left_alone()
    {
        using var app = new TestApp();
        var (session, membership) = await BookedSession(app);
        app.Clock.SetNow(Noon.AddMinutes(5));
        await app.Dispatcher.SendAsync(new MarkAttendance(session.Id.Value, session.Bookings.Single().MemberId.Value));
        app.Clock.SetNow(session.Slot.End.AddDays(2));

        var recorded = await Overdue(app).HandleAsync(new RecordOverdueNoShows());

        recorded.Value.ShouldBe(0);
        membership.RemainingVisits.ShouldBe(9);
    }

    private static RecordOverdueNoShowsHandler Overdue(TestApp app) => new(
        app.Services.GetRequiredService<IClassSessionRepository>(),
        app.Services.GetRequiredService<IUnitOfWork>(),
        app.Clock);

    private static async Task<(ClassSession, GymBooking.Domain.Membership.Membership)> BookedSession(TestApp app)
    {
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Noon);
        var member = app.AddMember();
        var membership = app.AddMembership(member);
        (await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value))).ShouldSucceed();
        return (session, membership);
    }
}
