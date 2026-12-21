using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Назва заняття, яку бачить адміністратор: «Йога для початківців».</summary>
public sealed record SessionTitle
{
    public const int MaxLength = 60;

    private SessionTitle(string value) => Value = value;

    public string Value { get; }

    public static SessionTitle Of(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Назва заняття обов'язкова.");
        }

        return trimmed.Length > MaxLength
            ? throw new DomainException($"Назва заняття не може бути довшою за {MaxLength} символів.")
            : new SessionTitle(trimmed);
    }

    public override string ToString() => Value;
}
