namespace GymBooking.Presentation.Formatting;

/// <summary>Телефон для читання: «+380 67 123 45 67» замість «+380671234567».</summary>
public static class PhoneFormat
{
    public static string Pretty(string phone)
    {
        ArgumentNullException.ThrowIfNull(phone);
        return phone.Length == 13 && phone.StartsWith("+380", StringComparison.Ordinal)
            ? $"{phone[..4]} {phone[4..6]} {phone[6..9]} {phone[9..11]} {phone[11..]}"
            : phone;
    }
}
