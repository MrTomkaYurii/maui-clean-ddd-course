using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step25;

public class Step25Tests
{
    private static readonly DateTimeOffset Friday = new(2027, 1, 15, 10, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset MondayNoon = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));
    private static readonly Trainer Irina = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);
    private static readonly Hall SmallHall = Hall.Add(HallName.Create("Мала зала").Value, Capacity.Create(12).Value);

    [Fact]
    public void Reading_value_of_failure_is_our_mistake() =>
        Should.Throw<InvalidOperationException>(() => SmallResult<int>.Fail("Місткість від 1 до 50.").Value);

    [Theory]
    [InlineData("", 12, 60, "Scheduling.Title")]
    [InlineData("Пілатес", 0, 60, "BR-14")]
    [InlineData("Пілатес", 12, 5, "Scheduling.Duration")]
    [InlineData("Пілатес", 20, 60, "BR-14")]   // більше, ніж уміщує мала зала
    public void First_broken_rule_stops_the_way(string title, int capacity, int minutes, string code)
    {
        var form = new SessionForm(title, capacity, MondayNoon, minutes);

        PlanFromForm.Plan(form, Irina, SmallHall, Friday).Error.Code.ShouldBe(code);
    }

    [Fact]
    public void Correct_form_becomes_a_session() =>
        PlanFromForm.Plan(new SessionForm(" Пілатес ", 12, MondayNoon, 60), Irina, SmallHall, Friday)
            .Value.Title.Value.ShouldBe("Пілатес");
}
