using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>Планування, перенесення і зміна місткості: BR-06, BR-14, I6.</summary>
public sealed class ClassSessionPlanningTests
{
    private static readonly DateTimeOffset Now = SessionBuilder.Now;

    [Fact]
    public void Scheduling_raises_SessionScheduled()
    {
        var trainer = Trainer.Add(TrainerName.Of("Олег Бондар"));
        var hall = Hall.Add(HallName.Of("Зал для йоги"), Capacity.Of(12));

        var session = ClassSession.Schedule(
            SessionTitle.Of("Пілатес"), trainer, hall,
            TimeSlot.Create(SessionBuilder.DefaultStart, TimeSpan.FromMinutes(55)), Capacity.Of(12), Now);

        var scheduled = session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<SessionScheduled>();
        scheduled.TrainerId.ShouldBe(trainer.Id);
        scheduled.HallId.ShouldBe(hall.Id);
        session.FreePlaces.ShouldBe(12);
    }

    [Fact]
    public void Session_capacity_cannot_exceed_hall_capacity()   // BR-14
    {
        var hall = Hall.Add(HallName.Of("Малий зал"), Capacity.Of(8));

        Should.Throw<DomainException>(() => new SessionBuilder().InHall(hall).WithCapacity(9).Build())
            .Rule.ShouldBe("BR-14");
    }

    [Fact]
    public void Inactive_trainer_cannot_get_new_sessions()
    {
        var trainer = Trainer.Add(TrainerName.Of("Петро Іваненко"));
        trainer.Deactivate();

        Should.Throw<DomainException>(() => new SessionBuilder().WithTrainer(trainer).Build());
    }

    [Fact]
    public void Session_cannot_be_scheduled_in_the_past()
    {
        Should.Throw<DomainException>(() => new SessionBuilder().StartingAt(SessionBuilder.Now.AddHours(-1)).Build());
    }

    [Fact]
    public void Capacity_cannot_drop_below_booked_count()   // I6
    {
        var hall = Hall.Add(HallName.Of("Великий зал"), Capacity.Of(20));
        var session = new SessionBuilder().InHall(hall).WithCapacity(5).Build();
        session.Book(MemberId.New(), Now);
        session.Book(MemberId.New(), Now);
        session.Book(MemberId.New(), Now);

        Should.Throw<DomainException>(() => session.ChangeCapacity(Capacity.Of(2), hall, Now)).Rule.ShouldBe("I6");
    }

    [Fact]
    public void Increasing_capacity_promotes_waitlisted_members()   // I4
    {
        var hall = Hall.Add(HallName.Of("Великий зал"), Capacity.Of(20));
        var session = new SessionBuilder().InHall(hall).WithCapacity(1).Build();
        session.Book(MemberId.New(), Now);
        var waiting = MemberId.New();
        session.Book(waiting, Now);
        session.ClearDomainEvents();

        session.ChangeCapacity(Capacity.Of(2), hall, Now);

        session.Waitlist.ShouldBeEmpty();
        session.DomainEvents.OfType<WaitlistPromoted>().ShouldHaveSingleItem().MemberId.ShouldBe(waiting);
    }

    [Fact]
    public void Rescheduling_moves_slot_and_lists_affected_members()
    {
        var session = new SessionBuilder().Build();
        var member = MemberId.New();
        session.Book(member, Now);
        session.ClearDomainEvents();
        var newSlot = TimeSlot.Create(SessionBuilder.DefaultStart.AddDays(1), TimeSpan.FromMinutes(60));

        session.Reschedule(newSlot, Now);

        session.Slot.ShouldBe(newSlot);
        session.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<SessionRescheduled>()
            .AffectedMembers.ShouldBe([member]);
    }
}
