using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step23;

public class Step23Tests
{
    [Fact]
    public void Equal_values_are_equal_objects()
    {
        new CapacityByHand(12).ShouldBe(new CapacityByHand(12));
        new CapacityThatThrows(12).ShouldBe(new CapacityThatThrows(12));
        Capacity.Create(12).Value.ShouldBe(Capacity.Create(12).Value);
    }

    [Fact]
    public void Open_constructor_accepts_minus_five() => new OpenCapacity(-5).Value.ShouldBe(-5);

    [Fact]
    public void With_expression_walks_around_the_factory()
    {
        var twelve = LeakyCapacity.Create(12);

        var broken = twelve with { Value = 500 };

        broken.Value.ShouldBe(500);
    }

    [Fact]
    public void Record_compares_lists_by_reference()
    {
        new WeekPlan([DayOfWeek.Monday]).ShouldNotBe(new WeekPlan([DayOfWeek.Monday]));
        new FixedWeekPlan([DayOfWeek.Monday]).ShouldBe(new FixedWeekPlan([DayOfWeek.Monday]));
    }

    [Theory]
    [InlineData(8, false)]    // закінчилося раніше
    [InlineData(9, false)]    // впритул перед
    [InlineData(10, true)]    // накладка на початок (на пів години)
    [InlineData(12, false)]   // впритул після
    public void Slots_overlap_only_when_both_start_before_the_other_ends(int hour, bool expected)
    {
        var offset = TimeSpan.FromHours(2);
        var pilates = TimeSlot.Create(new DateTimeOffset(2027, 1, 18, 10, 30, 0, offset), TimeSpan.FromMinutes(90)).Value;
        var other = TimeSlot.Create(new DateTimeOffset(2027, 1, 18, hour, 0, 0, offset), TimeSpan.FromMinutes(60)).Value;

        pilates.Overlaps(other).ShouldBe(expected);
        other.Overlaps(pilates).ShouldBe(expected);
    }
}
