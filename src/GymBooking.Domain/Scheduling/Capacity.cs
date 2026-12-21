using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Місткість: найбільша кількість записаних на заняття або людей у залі.
/// Value object: незмінний, порівнюється за значенням, сам перевіряє свою коректність (BR-14).
/// Створити некоректну місткість неможливо: конструктор закритий, фабрика повертає Result.
/// </summary>
public sealed record Capacity
{
    public const int Min = 1;
    public const int Max = 50;

    private Capacity(int value) => Value = value;

    public int Value { get; }

    public static Result<Capacity> Create(int value) =>
        value is < Min or > Max ? SchedulingErrors.CapacityOutOfRange : new Capacity(value);

    public bool Exceeds(Capacity other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Value > other.Value;
    }

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
