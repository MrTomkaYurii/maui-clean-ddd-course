using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step29;

/// <summary>Перша думка: порівняти слоти двох занять одного тренера.</summary>
public static class TrainerClash
{
    public static bool Exists(ClassSession one, ClassSession other) =>
        one.TrainerId == other.TrainerId && one.Slot.Overlaps(other.Slot);
}

public class Step29Tests
{
    private static readonly DateTimeOffset Friday = new(2027, 1, 15, 10, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset MondayNoon = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));
    private static readonly Trainer Irina = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);

    private static ClassSession Plan(string title, string hall, DateTimeOffset start) =>
        ClassSession.Schedule(
            SessionTitle.Create(title).Value, Irina,
            Hall.Add(HallName.Create(hall).Value, Capacity.Create(12).Value),
            TimeSlot.Create(start, TimeSpan.FromMinutes(60)).Value,
            Capacity.Create(12).Value, Friday).Value;

    [Fact]
    public void One_trainer_cannot_be_in_two_halls()
    {
        var pilates = Plan("Пілатес", "Мала зала", MondayNoon);
        var stretching = Plan("Стретчинг", "Велика зала", MondayNoon.AddMinutes(30));

        TrainerClash.Exists(pilates, stretching).ShouldBeTrue();
    }

    [Fact]
    public void Cancelled_session_still_clashes_in_the_first_version()
    {
        var pilates = Plan("Пілатес", "Мала зала", MondayNoon);
        var stretching = Plan("Стретчинг", "Велика зала", MondayNoon.AddMinutes(30));
        pilates.Cancel("Ремонт у залі", Friday);

        TrainerClash.Exists(pilates, stretching).ShouldBeTrue();   // помилка: пілатесу вже не буде
        ScheduleConflictChecker.EnsureNoConflicts(
            stretching.TrainerId, stretching.HallId, stretching.Slot, [pilates]).IsSuccess.ShouldBeTrue();
    }
}
