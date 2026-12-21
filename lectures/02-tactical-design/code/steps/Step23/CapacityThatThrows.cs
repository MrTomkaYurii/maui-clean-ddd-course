namespace GymBooking.Steps.Step23;

/// <summary>Місткість як value object: проміжний вигляд, який ще кидає виняток.</summary>
public sealed record CapacityThatThrows
{
    public const int Min = 1;
    public const int Max = 50;

    public CapacityThatThrows(int value)
    {
        if (value is < Min or > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(value), $"Місткість від {Min} до {Max}.");
        }

        Value = value;
    }

    public int Value { get; }

    public bool Exceeds(CapacityThatThrows other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Value > other.Value;
    }
}
