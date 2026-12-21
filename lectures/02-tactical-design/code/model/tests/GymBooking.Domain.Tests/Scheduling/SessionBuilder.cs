using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Scheduling;

/// <summary>
/// Будівник тестових занять. Тести описують лише те, що для них важливо
/// (місткість, час), а решту бере з розумних значень за замовчуванням.
/// </summary>
internal sealed class SessionBuilder
{
    /// <summary>«Зараз» у тестах: понеділок, 1 лютого 2027, 09:00 за київським часом.</summary>
    public static readonly DateTimeOffset Now = new(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2));

    /// <summary>Початок заняття за замовчуванням: середа, 3 лютого 2027, 18:00.</summary>
    public static readonly DateTimeOffset DefaultStart = new(2027, 2, 3, 18, 0, 0, TimeSpan.FromHours(2));

    private int _capacity = 10;
    private DateTimeOffset _start = DefaultStart;
    private Trainer _trainer = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);
    private Hall _hall = Hall.Add(HallName.Create("Великий зал").Value, Capacity.Create(20).Value);

    public SessionBuilder WithCapacity(int capacity)
    {
        _capacity = capacity;
        return this;
    }

    public SessionBuilder StartingAt(DateTimeOffset start)
    {
        _start = start;
        return this;
    }

    public SessionBuilder WithTrainer(Trainer trainer)
    {
        _trainer = trainer;
        return this;
    }

    public SessionBuilder InHall(Hall hall)
    {
        _hall = hall;
        return this;
    }

    /// <summary>Спроба запланувати заняття: для тестів, що перевіряють відмову.</summary>
    public Result<ClassSession> TrySchedule() =>
        ClassSession.Schedule(
            SessionTitle.Create("Йога для початківців").Value,
            _trainer,
            _hall,
            TimeSlot.Create(_start, TimeSpan.FromMinutes(60)).Value,
            Capacity.Create(_capacity).Value,
            Now);

    /// <summary>Заплановане заняття без подій планування: тести бачать лише власні події.</summary>
    public ClassSession Build()
    {
        var session = TrySchedule().Value;
        session.ClearDomainEvents();
        return session;
    }
}
