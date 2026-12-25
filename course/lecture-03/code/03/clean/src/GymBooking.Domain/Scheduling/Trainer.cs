using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Тренер студії. Малий агрегат: ім'я і ознака активності.</summary>
public sealed class Trainer : AggregateRoot<TrainerId>
{
    private Trainer(TrainerId id, TrainerName name) : base(id)
    {
        Name = name;
        IsActive = true;
    }

    public TrainerName Name { get; private set; }

    /// <summary>Неактивному тренеру не призначають нових занять; старі заняття лишаються в історії.</summary>
    public bool IsActive { get; private set; }

    public static Trainer Add(TrainerName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trainer = new Trainer(TrainerId.New(), name);
        trainer.Raise(new TrainerAdded(trainer.Id, name.Value));
        return trainer;
    }

    public void Rename(TrainerName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }

    public void Deactivate() => IsActive = false;
}
