using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Доменний сервіс для BR-06: тренер і зал без накладок.</summary>
public sealed class ScheduleConflictCheckerTests
{
    private static readonly Trainer Irina = Trainer.Add(TrainerName.Of("Ірина Мельник"));
    private static readonly Trainer Oleg = Trainer.Add(TrainerName.Of("Олег Бондар"));
    private static readonly Hall BigHall = Hall.Add(HallName.Of("Великий зал"), Capacity.Of(20));
    private static readonly Hall YogaHall = Hall.Add(HallName.Of("Зал для йоги"), Capacity.Of(12));

    private static readonly ClassSession Existing =
        new SessionBuilder().WithTrainer(Irina).InHall(BigHall).Build();   // 18:00–19:00

    [Fact]
    public void Same_trainer_at_overlapping_time_is_a_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(30), TimeSpan.FromMinutes(60));

        Should.Throw<DomainException>(() =>
                ScheduleConflictChecker.EnsureNoConflicts(Irina.Id, YogaHall.Id, slot, [Existing]))
            .Rule.ShouldBe("BR-06");
    }

    [Fact]
    public void Same_hall_at_overlapping_time_is_a_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(30), TimeSpan.FromMinutes(60));

        Should.Throw<DomainException>(() =>
            ScheduleConflictChecker.EnsureNoConflicts(Oleg.Id, BigHall.Id, slot, [Existing]));
    }

    [Fact]
    public void Back_to_back_sessions_do_not_conflict()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(60), TimeSpan.FromMinutes(60));

        Should.NotThrow(() => ScheduleConflictChecker.EnsureNoConflicts(Irina.Id, BigHall.Id, slot, [Existing]));
    }

    [Fact]
    public void Rescheduled_session_does_not_conflict_with_itself()
    {
        var slot = TimeSlot.Create(SessionBuilder.DefaultStart.AddMinutes(15), TimeSpan.FromMinutes(60));

        Should.NotThrow(() => ScheduleConflictChecker.EnsureNoConflicts(
            Irina.Id, BigHall.Id, slot, [Existing], ignoredSessionId: Existing.Id));
    }
}
