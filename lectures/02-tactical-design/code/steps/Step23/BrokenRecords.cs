namespace GymBooking.Steps.Step23;

/// <summary>Відкритий конструктор: −5 проходить без запитань.</summary>
public sealed record OpenCapacity(int Value);

/// <summary>Конструктор закрито, але init лишив чорний хід через with.</summary>
public sealed record LeakyCapacity
{
    private LeakyCapacity()
    {
    }

    public int Value { get; init; }

    public static LeakyCapacity Create(int value) =>
        value is < 1 or > 50
            ? throw new ArgumentOutOfRangeException(nameof(value))
            : new LeakyCapacity { Value = value };
}

/// <summary>Список усередині record порівнюється за посиланням.</summary>
public sealed record WeekPlan(List<DayOfWeek> Days);

/// <summary>Виправлення: рівність за вмістом написано явно.</summary>
public sealed record FixedWeekPlan(IReadOnlyList<DayOfWeek> Days)
{
    public bool Equals(FixedWeekPlan? other) => other is not null && Days.SequenceEqual(other.Days);

    public override int GetHashCode() => Days.Aggregate(0, HashCode.Combine);
}
