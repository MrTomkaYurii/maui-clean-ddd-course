using System.Text.RegularExpressions;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// Телефон клієнта в єдиному форматі +380XXXXXXXXX. Value object нормалізує введення
/// («067 123-45-67», «(067) 1234567»), тому порівняння телефонів для BR-13 стає простим порівнянням рядків.
/// </summary>
public sealed partial record PhoneNumber
{
    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static PhoneNumber Of(string? value)
    {
        var digits = string.Concat((value ?? string.Empty).Where(char.IsDigit));

        // 0671234567 → 380671234567; 380671234567 залишається як є.
        if (digits.Length == 10 && digits.StartsWith('0'))
        {
            digits = "38" + digits;
        }

        var normalized = "+" + digits;
        return UkrainianMobile().IsMatch(normalized)
            ? new PhoneNumber(normalized)
            : throw new DomainException("Телефон має бути у форматі +380XXXXXXXXX.");
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^\+380\d{9}$")]
    private static partial Regex UkrainianMobile();
}
