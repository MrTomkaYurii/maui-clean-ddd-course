namespace GymBooking.Domain;

/// <summary>Правила студії в одному місці. Ні бази, ні екрана тут немає.</summary>
public static class BookingRules
{
    public static readonly TimeSpan CancellationDeadline = TimeSpan.FromHours(2);

    public static bool HasFreePlace(ClassSession session) =>
        session.Members.Count < session.Capacity;

    public static bool CanCancel(ClassSession session, DateTime now) =>
        session.StartsAt - now >= CancellationDeadline;
}
