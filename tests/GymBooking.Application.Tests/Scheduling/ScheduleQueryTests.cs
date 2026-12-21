using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests.Scheduling;

public sealed class ScheduleQueryTests
{
    private static readonly DateTimeOffset Tuesday18 = TestApp.Monday9.AddDays(1).AddHours(9);

    [Fact]
    public async Task Schedule_lists_sessions_of_the_period_in_time_order_with_names()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer("Олена Коваль");
        var hall = app.AddHall("Зал 2");
        app.AddSession(trainer, hall, Tuesday18.AddDays(1));
        app.AddSession(trainer, hall, Tuesday18);
        app.AddSession(trainer, hall, Tuesday18.AddDays(10));

        var result = await app.Dispatcher.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7)));

        result.ShouldSucceed();
        result.Value.Count.ShouldBe(2);
        result.Value[0].Start.ShouldBe(Tuesday18);
        result.Value[0].TrainerName.ShouldBe("Олена Коваль");
        result.Value[0].HallName.ShouldBe("Зал 2");
        result.Value[0].Status.ShouldBe(SessionStatus.Scheduled);
    }

    [Fact]
    public async Task Schedule_boundaries_are_days_in_studio_time()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall();
        var lateMonday = new DateTimeOffset(2027, 2, 1, 23, 30, 0, TimeSpan.FromHours(2));
        app.AddSession(trainer, hall, lateMonday);

        var monday = await app.Dispatcher.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 1)));
        var tuesday = await app.Dispatcher.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 2), new DateOnly(2027, 2, 2)));

        monday.Value.Count.ShouldBe(1);
        tuesday.Value.ShouldBeEmpty();
    }

    [Fact]
    public async Task Too_long_period_is_rejected_by_the_validator()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 4, 1)));

        result.ShouldFailWith(ValidationErrors.Code);
    }

    [Fact]
    public async Task Session_details_show_bookings_and_waitlist_with_member_names()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18, capacity: 1);
        var olena = app.AddMember("Олена Шевчук", "+380501112233");
        var ihor = app.AddMember("Ігор Мельник", "+380671234567");
        app.AddMembership(olena);
        app.AddMembership(ihor);
        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, olena.Id.Value));
        await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Id.Value, ihor.Id.Value));

        var details = await app.Dispatcher.QueryAsync<GetSessionDetails, SessionDetailsDto>(
            new GetSessionDetails(session.Id.Value));

        details.ShouldSucceed();
        details.Value.Summary.Occupied.ShouldBe(1);
        details.Value.Bookings.ShouldHaveSingleItem()
            .ShouldBe(new AttendeeDto(olena.Id.Value, "Олена Шевчук", AttendeeStatus.Booked));
        details.Value.Waitlist.ShouldHaveSingleItem().ShouldBe(new WaitlistItemDto(1, ihor.Id.Value, "Ігор Мельник"));
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(1, true)]
    public async Task Session_details_tell_whether_cancelling_now_would_be_late(int hoursBeforeStart, bool expectedLate)
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Tuesday18);
        app.Clock.SetNow(Tuesday18.AddHours(-hoursBeforeStart));

        var details = await app.Dispatcher.QueryAsync<GetSessionDetails, SessionDetailsDto>(
            new GetSessionDetails(session.Id.Value));

        details.Value.CancellationWouldBeLate.ShouldBe(expectedLate);
    }

    [Fact]
    public void Every_booking_status_has_a_screen_status()
    {
        // Новий член BookingStatus без перекладу впаде тут, а не на екрані адміністратора.
        foreach (var status in Enum.GetValues<BookingStatus>())
        {
            Should.NotThrow(() => status.ToAttendeeStatus());
        }
    }
}
