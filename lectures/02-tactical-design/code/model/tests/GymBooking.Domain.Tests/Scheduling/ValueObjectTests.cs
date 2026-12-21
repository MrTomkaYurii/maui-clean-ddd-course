using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Value objects Розкладу: рівність за значенням і самоперевірка.</summary>
public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Capacity_outside_range_is_rejected(int value) =>
        Capacity.Create(value).ShouldFailWith("BR-14");

    [Fact]
    public void Value_objects_with_same_values_are_equal()
    {
        Capacity.Create(10).Value.ShouldBe(Capacity.Create(10).Value);
        SessionTitle.Create("  Йога ").Value.ShouldBe(SessionTitle.Create("Йога").Value);
    }

    [Fact]
    public void Identifiers_of_different_types_are_not_interchangeable()
    {
        // Цей тест — документація: рядок нижче не скомпілюється, якщо його розкоментувати.
        // TrainerId trainer = new HallId(Guid.NewGuid());
        var guid = Guid.NewGuid();
        new TrainerId(guid).ShouldBe(new TrainerId(guid));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(300)]
    public void Time_slot_duration_is_limited(int minutes) =>
        TimeSlot.Create(SessionBuilder.DefaultStart, TimeSpan.FromMinutes(minutes)).ShouldFail();

    [Fact]
    public void Time_slots_touching_at_boundary_do_not_overlap()
    {
        var first = TimeSlot.Create(SessionBuilder.DefaultStart, TimeSpan.FromHours(1)).Value;
        var second = TimeSlot.Create(SessionBuilder.DefaultStart.AddHours(1), TimeSpan.FromHours(1)).Value;

        first.Overlaps(second).ShouldBeFalse();
    }
}
