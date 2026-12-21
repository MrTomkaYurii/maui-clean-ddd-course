using GymBooking.Domain;
using Shouldly;
using Xunit;

namespace GymBooking.Application.Tests;

public class BookSessionTests
{
    private readonly ClassSession _pilates = new() { Id = 2, Title = "Пілатес", Capacity = 1 };

    [Fact]
    public async Task Booking_is_saved_when_there_is_a_place()
    {
        var source = new OneSessionSource(_pilates);

        var outcome = await new BookSession(source).ExecuteAsync(2, "Олена");

        outcome.ShouldBe(BookingOutcome.Booked);
        _pilates.Members.ShouldBe(["Олена"]);
        source.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Refusal_changes_nothing()
    {
        _pilates.Members.Add("Олена");
        var source = new OneSessionSource(_pilates);

        var outcome = await new BookSession(source).ExecuteAsync(2, "Ігор");

        outcome.ShouldBe(BookingOutcome.NoPlaces);
        _pilates.Members.ShouldBe(["Олена"]);
        source.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Unknown_session_is_an_answer_and_not_an_exception()
    {
        var outcome = await new BookSession(new OneSessionSource(_pilates)).ExecuteAsync(404, "Олена");

        outcome.ShouldBe(BookingOutcome.SessionNotFound);
    }
}
