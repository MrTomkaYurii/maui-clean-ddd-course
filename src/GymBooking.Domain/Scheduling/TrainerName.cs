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

    public static Result<TrainerName> Create(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength
            ? SchedulingErrors.TrainerNameInvalid
            : new TrainerName(trimmed);
    }

    public override string ToString() => Value;
}
