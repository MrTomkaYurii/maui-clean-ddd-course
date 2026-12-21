using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests;

public class BookSessionTests
{
    private readonly MemberId _olena = MemberId.New();
    private readonly MemberId _ihor = MemberId.New();
    private readonly StoppedClock _nine = new(Monday.At(9));

    [Fact]
    public async Task Booking_is_saved_when_there_is_a_place()
    {
        var pilates = Monday.Pilates(capacity: 1);
        var source = new OneSessionSource(pilates);

        var result = await new BookSession(source, _nine).ExecuteAsync(pilates.Id, _olena);

        result.Value.ShouldBeOfType<BookingOutcome.Booked>();
        pilates.FreePlaces.ShouldBe(0);
        source.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Waitlisted_member_is_saved_too()
    {
        var pilates = Monday.Pilates(capacity: 1, _olena);
        var source = new OneSessionSource(pilates);

        var result = await new BookSession(source, _nine).ExecuteAsync(pilates.Id, _ihor);

        result.Value.ShouldBe(new BookingOutcome.Waitlisted(1));
        source.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Refusal_of_the_model_saves_nothing()
    {
        var pilates = Monday.Pilates(capacity: 12, _olena);
        var source = new OneSessionSource(pilates);

        var result = await new BookSession(source, _nine).ExecuteAsync(pilates.Id, _olena);

        result.Error.ShouldBe(SchedulingErrors.AlreadyBooked);
        source.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Unknown_session_is_an_answer_and_not_an_exception()
    {
        var source = new OneSessionSource(Monday.Pilates(capacity: 12));

        var result = await new BookSession(source, _nine).ExecuteAsync(ClassSessionId.New(), _olena);

        result.Error.ShouldBe(ApplicationErrors.SessionNotFound);
    }
}
