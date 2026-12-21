using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Місткість: найбільша кількість записаних на заняття або найбільша кількість людей у залі.
/// Value object: незмінний, порівнюється за значенням, сам перевіряє свою коректність (BR-14).
/// </summary>
public sealed record Capacity
{
    public const int Min = 1;
    public const int Max = 50;

    private Capacity(int value) => Value = value;

    public int Value { get; }

    public static Capacity Of(int value) =>
        value is < Min or > Max
            ? throw new DomainException($"Місткість має бути від {Min} до {Max}, отримано {value}.", "BR-14")
            : new Capacity(value);

    public bool Exceeds(Capacity other) => Value > other.Value;

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
