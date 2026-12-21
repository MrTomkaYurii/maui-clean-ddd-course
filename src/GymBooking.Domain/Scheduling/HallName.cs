using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Назва залу: «Великий зал», «Зал для йоги».</summary>
public sealed record HallName
{
    public const int MaxLength = 40;

    private HallName(string value) => Value = value;

    public string Value { get; }

    public static HallName Of(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Назва залу обов'язкова.");
        }

        return trimmed.Length > MaxLength
            ? throw new DomainException($"Назва залу не може бути довшою за {MaxLength} символів.")
            : new HallName(trimmed);
    }

    public override string ToString() => Value;
}
