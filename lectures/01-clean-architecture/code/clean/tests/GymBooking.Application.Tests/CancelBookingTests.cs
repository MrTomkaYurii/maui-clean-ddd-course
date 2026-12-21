using GymBooking.Domain;
using Shouldly;
using Xunit;

namespace GymBooking.Application.Tests;

public class CancelBookingTests
{
    private static readonly DateTime Noon = new(2027, 1, 18, 12, 0, 0);

    [Theory]
    [InlineData(10, 0, CancellationOutcome.Cancelled)]
    [InlineData(10, 1, CancellationOutcome.TooLate)]
    public async Task Deadline_is_two_hours(int hour, int minute, CancellationOutcome expected)
    {
        var session = new ClassSession { Id = 2, StartsAt = Noon, Capacity = 12, Members = ["Олена"] };
        var clock = new StoppedClock(Noon.Date.AddHours(hour).AddMinutes(minute));

        var outcome = await new CancelBooking(new OneSessionSource(session), clock).ExecuteAsync(2, "Олена");

        outcome.ShouldBe(expected);
    }
}
