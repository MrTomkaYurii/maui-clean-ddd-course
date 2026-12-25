using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests;

public class CancelBookingTests
{
    private readonly MemberId _olena = MemberId.New();
    private readonly MemberId _ihor = MemberId.New();

    [Theory]
    [InlineData(10, 0, CancellationOutcome.InTime)]
    [InlineData(10, 1, CancellationOutcome.Late)]
    public async Task Late_cancellation_starts_two_hours_before(int hour, int minute, CancellationOutcome expected)
    {
        var pilates = Monday.Pilates(capacity: 12, _olena);
        var clock = new StoppedClock(Monday.At(hour, minute));

        var result = await new CancelBooking(new OneSessionSource(pilates), clock).ExecuteAsync(pilates.Id, _olena);

        result.Value.ShouldBe(expected);
    }

    [Fact]
    public async Task First_in_the_queue_takes_the_freed_place()
    {
        var pilates = Monday.Pilates(capacity: 1, _olena, _ihor);
        var source = new OneSessionSource(pilates);

        await new CancelBooking(source, new StoppedClock(Monday.At(9))).ExecuteAsync(pilates.Id, _olena);

        pilates.Waitlist.ShouldBeEmpty();
        pilates.Bookings.Single(b => b.IsActive).MemberId.ShouldBe(_ihor);
        source.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task After_the_start_nothing_is_cancelled_or_saved()
    {
        var pilates = Monday.Pilates(capacity: 12, _olena);
        var source = new OneSessionSource(pilates);

        var result = await new CancelBooking(source, new StoppedClock(Monday.At(12))).ExecuteAsync(pilates.Id, _olena);

        result.Error.ShouldBe(SchedulingErrors.CancellationClosed);
        source.SaveCount.ShouldBe(0);
    }
}
