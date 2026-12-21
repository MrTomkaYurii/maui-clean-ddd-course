using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Скасування запису і переведення з листа очікування: BR-04, BR-05, I4.</summary>
public sealed class ClassSessionCancellationTests
{
    private static readonly DateTimeOffset Now = SessionBuilder.Now;

    [Fact]
    public void Cancelling_in_time_raises_BookingCancelled()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.ClearDomainEvents();

        session.CancelBooking(member, Now);

        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<BookingCancelled>();
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Cancelled);
        session.FreePlaces.ShouldBe(session.Capacity.Value);
    }

    [Fact]
    public void Cancelling_less_than_two_hours_before_start_is_late()   // BR-04
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.ClearDomainEvents();
        var ninetyMinutesBefore = session.Slot.Start.AddMinutes(-90);

        session.CancelBooking(member, ninetyMinutesBefore);

        var late = session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<LateCancellationRecorded>();
        late.SessionDate.ShouldBe(session.Date);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.CancelledLate);
    }

    [Fact]
    public void Cancelling_exactly_two_hours_before_start_is_not_late()   // межа BR-04
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.ClearDomainEvents();

        session.CancelBooking(member, session.Slot.Start - ClassSession.LateCancellationWindow);

        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<BookingCancelled>();
    }

    [Fact]
    public void Cancelling_booking_promotes_first_waitlisted()   // I4, BR-05 (таблиця 2.47)
    {
        var session = new SessionBuilder().WithCapacity(1).Build();
        var booked = MemberId.New();
        var firstInLine = MemberId.New();
        var secondInLine = MemberId.New();
        session.Book(booked, Now);
        session.Book(firstInLine, Now.AddMinutes(1));
        session.Book(secondInLine, Now.AddMinutes(2));
        session.ClearDomainEvents();

        session.CancelBooking(booked, Now.AddHours(1));

        session.Bookings.Single(b => b.IsActive).MemberId.ShouldBe(firstInLine);
        session.Waitlist.ShouldHaveSingleItem().MemberId.ShouldBe(secondInLine);
        session.DomainEvents.OfType<WaitlistPromoted>().ShouldHaveSingleItem().MemberId.ShouldBe(firstInLine);
        session.FreePlaces.ShouldBe(0);
    }

    [Fact]
    public void Cancelling_after_start_is_rejected()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);

        Should.Throw<DomainException>(() => session.CancelBooking(member, session.Slot.Start)).Rule.ShouldBe("BR-04");
    }

    [Fact]
    public void Leaving_waitlist_removes_entry()
    {
        var session = new SessionBuilder().WithCapacity(1).Build();
        session.Book(MemberId.New(), Now);
        var waiting = MemberId.New();
        session.Book(waiting, Now);

        session.LeaveWaitlist(waiting);

        session.Waitlist.ShouldBeEmpty();
    }

    [Fact]
    public void Studio_cancellation_closes_bookings_and_waitlist()   // BR-11
    {
        var session = new SessionBuilder().WithCapacity(1).Build();
        var booked = MemberId.New();
        var waiting = MemberId.New();
        session.Book(booked, Now);
        session.Book(waiting, Now);
        session.ClearDomainEvents();

        session.Cancel("Ремонт у залі", Now);

        session.IsCancelled.ShouldBeTrue();
        session.PhaseAt(Now).ShouldBe(SessionPhase.Cancelled);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.CancelledBySession);
        session.Waitlist.ShouldBeEmpty();
        var cancelled = session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<SessionCancelled>();
        cancelled.AffectedMembers.ShouldBe([booked, waiting]);
    }

    [Fact]
    public void Studio_cancellation_requires_reason()
    {
        var session = new SessionBuilder().Build();

        Should.Throw<DomainException>(() => session.Cancel("  ", Now)).Rule.ShouldBe("BR-11");
    }
}
