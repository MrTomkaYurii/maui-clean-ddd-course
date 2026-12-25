using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Ім'я клієнта так, як його записує адміністратор: «Олена Коваль».</summary>
public sealed record PersonName
{
    public const int MinLength = 2;
    public const int MaxLength = 80;

    private PersonName(string value) => Value = value;

    public string Value { get; }

    public static Result<PersonName> Create(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length < MinLength || trimmed.Length > MaxLength
            ? MembershipErrors.NameInvalid
            : new PersonName(trimmed);
    }

    public override string ToString() => Value;
}
