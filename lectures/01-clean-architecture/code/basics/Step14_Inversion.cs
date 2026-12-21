// Крок 1.4. Інверсія залежностей: правило оголошує, що йому потрібно, а сховище це виконує.
namespace Basics.Step14;

public interface IBookingStore
{
    int CountBookings(long sessionId);
    void Add(long sessionId, string member);
}

public class BookingService
{
    private readonly IBookingStore _store;

    public BookingService(IBookingStore store) => _store = store;

    public bool Book(long sessionId, int capacity, string member)
    {
        if (_store.CountBookings(sessionId) >= capacity)
        {
            return false;
        }

        _store.Add(sessionId, member);
        return true;
    }
}

// Реалізація в пам'яті. Поруч може жити друга, із SQL: сервіс різниці не побачить.
public class ListBookingStore : IBookingStore
{
    private readonly List<(long SessionId, string Member)> _bookings = [];

    public int CountBookings(long sessionId) => _bookings.Count(b => b.SessionId == sessionId);
    public void Add(long sessionId, string member) => _bookings.Add((sessionId, member));
}

public static class Demo
{
    public static void Run()
    {
        // Підготовка: зала на 2 місця.
        var service = new BookingService(new ListBookingStore());

        // Дія.
        var first = service.Book(1, 2, "Олена");
        var second = service.Book(1, 2, "Марія");
        var third = service.Book(1, 2, "Ігор");

        // Перевірка.
        Check.That(first && second, "двоє записалися");
        Check.That(!third, "третьому відмовлено");
    }
}
