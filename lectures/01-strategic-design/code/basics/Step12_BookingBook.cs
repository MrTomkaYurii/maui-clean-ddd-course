namespace Basics.Step12;

public record Booking(int SessionId, int MemberId);

public class BookingBook
{
    private const int SmallHallCapacity = 12;
    private readonly List<Booking> _bookings = [];

    public bool BookSession(int sessionId, int memberId)
    {
        var occupiedPlaces = _bookings.Count(b => b.SessionId == sessionId);
        if (occupiedPlaces >= SmallHallCapacity)
        {
            return false;
        }

        _bookings.Add(new Booking(sessionId, memberId));
        return true;
    }
}
