using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Ім'я тренера в контексті Розклад. У контексті Абонементи є власний тип PersonName:
/// спільне ядро містить лише MemberId, тому типи для імен не діляться між контекстами.
/// </summary>
public sealed record TrainerName
{
    public const int MaxLength = 80;

    private TrainerName(string value) => Value = value;

    public string Value { get; }

    public static TrainerName Of(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Ім'я тренера обов'язкове.");
        }

        return trimmed.Length > MaxLength
            ? throw new DomainException($"Ім'я тренера не може бути довшим за {MaxLength} символів.")
            : new TrainerName(trimmed);
    }

    public override string ToString() => Value;
}
