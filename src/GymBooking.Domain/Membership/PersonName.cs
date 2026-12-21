using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Ім'я клієнта так, як його записує адміністратор: «Олена Коваль».</summary>
public sealed record PersonName
{
    public const int MinLength = 2;
    public const int MaxLength = 80;

    private PersonName(string value) => Value = value;

    public string Value { get; }

    public static PersonName Of(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length < MinLength || trimmed.Length > MaxLength
            ? throw new DomainException($"Ім'я клієнта має містити від {MinLength} до {MaxLength} символів.")
            : new PersonName(trimmed);
    }

    public override string ToString() => Value;
}
