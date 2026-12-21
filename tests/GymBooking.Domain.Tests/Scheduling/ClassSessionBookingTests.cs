using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Запис на заняття: інваріанти I1–I3 і правила BR-01–BR-03.</summary>
public sealed class ClassSessionBookingTests
{
    private static readonly DateTimeOffset Now = SessionBuilder.Now;

    [Fact]
    public void Booking_with_free_places_creates_active_booking_and_raises_MemberBooked()
    {
        var session = new SessionBuilder().WithCapacity(2).Build();
        var member = MemberId.New();

        var outcome = session.Book(member, Now);

        var booked = outcome.ShouldBeOfType<BookingOutcome.Booked>();
        session.OccupiedPlaces.ShouldBe(1);
        session.Bookings.ShouldHaveSingleItem().Id.ShouldBe(booked.BookingId);
        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MemberBooked>().MemberId.ShouldBe(member);
    }

    [Fact]
    public void Booking_full_session_puts_member_on_waitlist()   // I1, BR-01
    {
        var session = new SessionBuilder().WithCapacity(1).Build();
        session.Book(MemberId.New(), Now);

        var outcome = session.Book(MemberId.New(), Now);

        outcome.ShouldBe(new BookingOutcome.Waitlisted(1));
        session.OccupiedPlaces.ShouldBe(1);
        session.Waitlist.Count.ShouldBe(1);
        session.DomainEvents.OfType<MemberWaitlisted>().ShouldHaveSingleItem().Position.ShouldBe(1);
    }

    [Fact]
    public void Member_cannot_book_the_same_session_twice()   // I2, BR-02
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);

        var error = Should.Throw<DomainException>(() => session.Book(member, Now));

        error.Rule.ShouldBe("BR-02");
    }

    [Fact]
    public void Waitlisted_member_cannot_book_again()   // I2, BR-02
    {
        var session = new SessionBuilder().WithCapacity(1).Build();
        session.Book(MemberId.New(), Now);
        var waiting = MemberId.New();
        session.Book(waiting, Now);

        Should.Throw<DomainException>(() => session.Book(waiting, Now)).Rule.ShouldBe("BR-02");
    }

    [Fact]
    public void Booking_after_start_is_rejected()   // I3, BR-03
    {
        var session = new SessionBuilder().Build();
        var afterStart = session.Slot.Start.AddMinutes(1);

        Should.Throw<DomainException>(() => session.Book(MemberId.New(), afterStart)).Rule.ShouldBe("BR-03");
    }

    [Fact]
    public void Booking_cancelled_session_is_rejected()   // I3
    {
        var session = new SessionBuilder().Build();
        session.Cancel("Тренер захворів", Now);

        Should.Throw<DomainException>(() => session.Book(MemberId.New(), Now));
    }

    [Fact]
    public void Member_can_book_again_after_cancelling()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.CancelBooking(member, Now);

        var outcome = session.Book(member, Now.AddHours(1));

        outcome.ShouldBeOfType<BookingOutcome.Booked>();
        session.Bookings.Count.ShouldBe(2);
        session.OccupiedPlaces.ShouldBe(1);
    }
}
