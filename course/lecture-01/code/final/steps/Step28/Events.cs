using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step28;

/// <summary>Подія, що тримає живу сутність: її вміст змінюється вже після того, як факт стався.</summary>
public sealed record SessionRescheduledWithEntity(ClassSession Session);

/// <summary>Лічильник, який вірить, що подія прийде рівно раз.</summary>
public class NaiveMembership(int visits)
{
    public int VisitsLeft { get; private set; } = visits;

    public void ConsumeVisit() => VisitsLeft--;
}

/// <summary>Лічильник, який пам'ятає, за що вже списав.</summary>
public class CarefulMembership(int visits)
{
    private readonly HashSet<Guid> _consumed = [];

    public int VisitsLeft { get; private set; } = visits;

    public bool ConsumeVisit(Guid booking)
    {
        if (!_consumed.Add(booking))
        {
            return false;
        }

        VisitsLeft--;
        return true;
    }
}

public class Step28Tests
{
    private static readonly DateTimeOffset Friday = new(2027, 1, 15, 10, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset MondayNoon = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Event_with_an_entity_changes_its_mind()
    {
        var session = ClassSession.Schedule(
            SessionTitle.Create("Пілатес").Value,
            Trainer.Add(TrainerName.Create("Ірина Мельник").Value),
            Hall.Add(HallName.Create("Мала зала").Value, Capacity.Create(12).Value),
            TimeSlot.Create(MondayNoon, TimeSpan.FromMinutes(60)).Value,
            Capacity.Create(12).Value, Friday).Value;
        var movedToOne = TimeSlot.Create(MondayNoon.AddHours(1), TimeSpan.FromMinutes(60)).Value;
        session.Reschedule(movedToOne, Friday);
        var happened = new SessionRescheduledWithEntity(session);

        session.Reschedule(TimeSlot.Create(MondayNoon.AddHours(3), TimeSpan.FromMinutes(60)).Value, Friday);

        happened.Session.Slot.ShouldNotBe(movedToOne);   // «факт» про 13:00 тепер каже 15:00
    }

    [Fact]
    public void Second_delivery_steals_a_visit()
    {
        var naive = new NaiveMembership(8);
        var careful = new CarefulMembership(8);
        var booking = Guid.NewGuid();

        naive.ConsumeVisit();
        naive.ConsumeVisit();
        careful.ConsumeVisit(booking);
        careful.ConsumeVisit(booking);

        naive.VisitsLeft.ShouldBe(6);
        careful.VisitsLeft.ShouldBe(7);
    }
}
