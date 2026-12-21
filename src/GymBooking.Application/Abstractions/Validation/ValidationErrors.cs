using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Validation;

/// <summary>Згортання кількох помилок форми в одну помилку з кодом Validation.</summary>
public static class ValidationErrors
{
    public const string Code = "Validation";

    public static Error Combine(IReadOnlyCollection<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors.Count == 1
            ? new Error(Code, errors.First().Message)
            : new Error(Code, string.Join(" ", errors.Select(e => e.Message)));
    }

    /// <summary>Повертає помилку, якщо ідентифікатор порожній.</summary>
    public static IEnumerable<Error> RequireId(Guid value, string what)
    {
        if (value == Guid.Empty)
        {
            yield return new Error(Code, $"Не вказано {what}.");
        }
    }
}
