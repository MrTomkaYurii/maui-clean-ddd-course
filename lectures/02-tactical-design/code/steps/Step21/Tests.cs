namespace GymBooking.Steps.Step21;

public class Step21Tests
{
    [Fact]
    public void Second_service_forgets_the_rule()
    {
        var pilates = new AnemicSession { Capacity = 1 };
        new BookingService().Book(pilates, MemberId.New());

        new QuickBookingService().BookWalkIn(pilates, MemberId.New());

        pilates.Booked.Count.ShouldBe(2);   // двоє на одному місці, і жодної помилки
    }

    [Fact]
    public void Service_checks_the_booked_but_not_the_waitlist()
    {
        var pilates = new AnemicSession { Capacity = 1 };
        var service = new BookingService();
        service.Book(pilates, MemberId.New());
        var olena = MemberId.New();

        service.Book(pilates, olena);
        service.Book(pilates, olena);

        pilates.Waitlist.Count.ShouldBe(2);   // Олена стоїть у черзі двічі
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(51)]
    public void Guarded_session_refuses_impossible_capacity(int capacity) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new GuardedSession(capacity));

    [Fact]
    public void Guarded_session_keeps_both_rules()
    {
        var pilates = new GuardedSession(capacity: 1);
        var olena = MemberId.New();

        pilates.Book(MemberId.New()).ShouldBeTrue();
        pilates.Book(olena).ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => pilates.Book(olena));

        pilates.BookedCount.ShouldBe(1);
        pilates.WaitlistCount.ShouldBe(1);
    }
}
