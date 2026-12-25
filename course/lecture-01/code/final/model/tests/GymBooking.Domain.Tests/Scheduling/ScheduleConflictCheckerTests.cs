using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Доменний сервіс для BR-06: тренер і зал без накладок.</summary>
public sealed class ScheduleConflictCheckerTests
{
    private static readonly Trainer Irina = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);
    private static readonly Trainer Oleg = Trainer.Add(TrainerName.Create("Олег Бондар").Value);
    private static readonly Hall BigHall = Hall.Add(HallName.Create("Великий зал").Value, Capacity.Create(20).Value);
    private static readonly Hall YogaHall = Hall.Add(HallName.Create("Зал для йоги").Value, Capacity.Create(12).Value);

    private static readonly ClassSession Existing =
        new SessionBuilder().WithTrainer(Irina).InHall(BigHall).Build();   // 18:00–19:00

    [Fact]
    public void Same_trainer_at_overlapping_time_is_a_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(30), TimeSpan.FromMinutes(60)).Value;

        ScheduleConflictChecker.EnsureNoConflicts(Irina.Id, YogaHall.Id, slot, [Existing]).ShouldFailWith("BR-06");
    }

    [Fact]
    public void Same_hall_at_overlapping_time_is_a_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(30), TimeSpan.FromMinutes(60)).Value;

        ScheduleConflictChecker.EnsureNoConflicts(Oleg.Id, BigHall.Id, slot, [Existing]).ShouldFail();
    }

    [Fact]
    public void Back_to_back_sessions_do_not_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(60), TimeSpan.FromMinutes(60)).Value;

        ScheduleConflictChecker.EnsureNoConflicts(Irina.Id, BigHall.Id, slot, [Existing]).ShouldSucceed();
    }

    [Fact]
    public void Rescheduled_session_does_not_conflict_with_itself()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(15), TimeSpan.FromMinutes(60)).Value;

        ScheduleConflictChecker.EnsureNoConflicts(
            Irina.Id, BigHall.Id, slot, [Existing], ignoredSessionId: Existing.Id).ShouldSucceed();
    }
}
