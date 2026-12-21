namespace GymBooking.Lab;

public class BookingServiceTests
{
    [Fact]
    public void Books_while_there_is_a_free_place()
    {
        var service = new BookingService(new ListBookingStore());

        var booked = service.Book(sessionId: 1, capacity: 12, "Олена");

        booked.ShouldBeTrue();
    }

    [Fact]
    public void Refuses_the_thirteenth_member()
    {
        // Підготовка: мала зала, усі дванадцять місць зайнято.
        var store = new ListBookingStore();
        var service = new BookingService(store);
        for (var i = 1; i <= 12; i++)
        {
            service.Book(sessionId: 1, capacity: 12, $"Клієнт {i}");
        }

        // Дія.
        var booked = service.Book(sessionId: 1, capacity: 12, "Тринадцятий");

        // Перевірка: відмовлено, і зайвого запису не з'явилося.
        booked.ShouldBeFalse();
        store.CountBookings(1).ShouldBe(12);
    }
}
