using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Відмітка відвідування і неявки: I5, BR-12, політика P8.</summary>
public sealed class ClassSessionAttendanceTests
{
    private static readonly DateTimeOffset Now = SessionBuilder.Now;

    [Fact]
    public void Marking_attendance_during_session_raises_AttendanceMarked()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.ClearDomainEvents();

        session.MarkAttendance(member, session.Slot.Start.AddMinutes(5));

        var marked = session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<AttendanceMarked>();
        marked.MemberId.ShouldBe(member);
        marked.SessionDate.ShouldBe(new DateOnly(2027, 2, 3));
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Attended);
    }

    [Theory]
    [InlineData(-1)]        // за хвилину до початку
    [InlineData(25 * 60 + 1)]   // хвилина після кінця вікна: завершення (60 хв) + 24 год
    public void Marking_attendance_outside_window_is_rejected(int minutesFromStart)   // I5, BR-12
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);

        var moment = session.Slot.Start.AddMinutes(minutesFromStart);

        Should.Throw<DomainException>(() => session.MarkAttendance(member, moment)).Rule.ShouldBe("BR-12");
    }

    [Fact]
    public void Attendance_cannot_be_marked_twice()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.MarkAttendance(member, session.Slot.Start);

        Should.Throw<DomainException>(() => session.MarkAttendance(member, session.Slot.Start.AddMinutes(1)));
    }

    [Fact]
    public void No_show_can_be_recorded_only_after_session_ends()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);

        Should.Throw<DomainException>(() => session.MarkNoShow(member, session.Slot.Start.AddMinutes(10)));

        session.MarkNoShow(member, session.Slot.End.AddMinutes(10));
        session.Bookings.Single().Status.ShouldBe(BookingStatus.NoShow);
    }

    [Fact]
    public void Unmarked_bookings_become_no_shows_after_marking_window()   // P8
    {
        var session = new SessionBuilder().Build();
        var came = MemberId.New();
        var absent = MemberId.New();
        session.Book(came, Now);
        session.Book(absent, Now);
        session.MarkAttendance(came, session.Slot.Start);
        session.ClearDomainEvents();

        var tooEarly = session.RecordNoShowsAfterMarkingWindow(session.Slot.End.AddHours(23));
        var recorded = session.RecordNoShowsAfterMarkingWindow(session.Slot.End.AddHours(25));

        tooEarly.ShouldBe(0);
        recorded.ShouldBe(1);
        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<NoShowRecorded>().MemberId.ShouldBe(absent);
    }

    [Fact]
    public void Phase_is_computed_from_time()
    {
        var session = new SessionBuilder().Build();

        session.PhaseAt(Now).ShouldBe(SessionPhase.Scheduled);
        session.PhaseAt(session.Slot.Start).ShouldBe(SessionPhase.InProgress);
        session.PhaseAt(session.Slot.End).ShouldBe(SessionPhase.Completed);
    }
}
