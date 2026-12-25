namespace GymBooking.Lab;

/// <summary>Що правилу потрібно від сховища. Більше нічого про сховище воно не знає.</summary>
public interface IBookingStore
{
    int CountBookings(long sessionId);
    void Add(long sessionId, string member);
}

/// <summary>Правило студії: записів не більше, ніж місць.</summary>
public class BookingService(IBookingStore store)
{
    public bool Book(long sessionId, int capacity, string member)
    {
        if (store.CountBookings(sessionId) >= capacity)
        {
            return false;
        }

        store.Add(sessionId, member);
        return true;
    }
}
