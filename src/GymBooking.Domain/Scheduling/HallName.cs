using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Назва залу: «Великий зал», «Зал для йоги».</summary>
public sealed record HallName
{
    public const int MaxLength = 40;

    private HallName(string value) => Value = value;

    public string Value { get; }

    public static Result<HallName> Create(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength
            ? SchedulingErrors.HallNameInvalid
            : new HallName(trimmed);
    }

    public override string ToString() => Value;
}
