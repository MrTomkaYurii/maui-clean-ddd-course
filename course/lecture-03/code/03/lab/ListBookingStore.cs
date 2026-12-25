namespace GymBooking.Lab;

/// <summary>Сховище в пам'яті: для правила воно нічим не гірше за базу.</summary>
public class ListBookingStore : IBookingStore
{
    private readonly List<(long SessionId, string Member)> _bookings = [];

    public int CountBookings(long sessionId) => _bookings.Count(b => b.SessionId == sessionId);

    public void Add(long sessionId, string member) => _bookings.Add((sessionId, member));
}
