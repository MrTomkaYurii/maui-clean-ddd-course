namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Результат команди «Записати клієнта». Запис на повне заняття — не помилка, а інший
/// нормальний результат, тому метод повертає один із двох варіантів, а не кидає виняток.
/// </summary>
public abstract record BookingOutcome
{
    private BookingOutcome()
    {
    }

    /// <summary>Клієнта записано, місце зарезервовано.</summary>
    public sealed record Booked(BookingId BookingId) : BookingOutcome;

    /// <summary>Місць немає, клієнта поставлено в лист очікування на вказану позицію (від 1).</summary>
    public sealed record Waitlisted(int Position) : BookingOutcome;
}
