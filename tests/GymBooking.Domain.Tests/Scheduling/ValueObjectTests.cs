using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Value objects Розкладу: рівність за значенням і самоперевірка.</summary>
public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Capacity_outside_range_is_rejected(int value) =>
        Should.Throw<DomainException>(() => Capacity.Of(value)).Rule.ShouldBe("BR-14");

    [Fact]
    public void Value_objects_with_same_values_are_equal()
    {
        Capacity.Of(10).ShouldBe(Capacity.Of(10));
        SessionTitle.Of("  Йога ").ShouldBe(SessionTitle.Of("Йога"));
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
        Should.Throw<DomainException>(() =>
            TimeSlot.Create(SessionBuilder.DefaultStart, TimeSpan.FromMinutes(minutes)));

    [Fact]
    public void Time_slots_touching_at_boundary_do_not_overlap()
    {
        var first = TimeSlot.Create(SessionBuilder.DefaultStart, TimeSpan.FromHours(1));
        var second = TimeSlot.Create(SessionBuilder.DefaultStart.AddHours(1), TimeSpan.FromHours(1));

        first.Overlaps(second).ShouldBeFalse();
    }
}
