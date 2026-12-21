namespace Basics.Step18.Events;

// Опублікована мова Розкладу: лише факт та ідентифікатори.
public record AttendanceMarked(int BookingId, int MemberId, DateOnly SessionDate);

// Розклад оголошує факт і не знає, хто його почує.
public class Session
{
    public event Action<AttendanceMarked>? Happened;

    public void MarkAttendance(int bookingId, int memberId, DateOnly date) =>
        Happened?.Invoke(new AttendanceMarked(bookingId, memberId, date));
}

// Абонементи самі вирішують, що означає для них чужий факт.
public class Membership(int visitsLeft)
{
    private readonly HashSet<int> _paidBookings = [];

    public int VisitsLeft { get; private set; } = visitsLeft;

    public void When(AttendanceMarked fact)
    {
        // BR-08: за один запис списуємо рівно один візит, хоч би скільки разів про нього сказали.
        if (_paidBookings.Add(fact.BookingId))
        {
            VisitsLeft--;
        }
    }
}
