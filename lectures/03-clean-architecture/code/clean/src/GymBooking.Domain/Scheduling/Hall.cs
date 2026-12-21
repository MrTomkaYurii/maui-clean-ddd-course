using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Зал студії з найбільшою місткістю. Унікальність назви перевіряє сценарій.</summary>
public sealed class Hall : AggregateRoot<HallId>
{
    private Hall(HallId id, HallName name, Capacity maxCapacity) : base(id)
    {
        Name = name;
        MaxCapacity = maxCapacity;
    }

    public HallName Name { get; private set; }

    public Capacity MaxCapacity { get; private set; }

    public static Hall Add(HallName name, Capacity maxCapacity)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(maxCapacity);
        var hall = new Hall(HallId.New(), name, maxCapacity);
        hall.Raise(new HallAdded(hall.Id, name.Value, maxCapacity.Value));
        return hall;
    }

    public void Rename(HallName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }
}
