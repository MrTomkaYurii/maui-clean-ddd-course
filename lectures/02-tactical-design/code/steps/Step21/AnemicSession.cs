namespace GymBooking.Steps.Step21;

/// <summary>Анемічна версія: клас зберігає дані, правила живуть деінде.</summary>
public class AnemicSession
{
    public int Capacity { get; set; }

    public bool IsCancelled { get; set; }

    public List<MemberId> Booked { get; set; } = [];

    public List<MemberId> Waitlist { get; set; } = [];
}

/// <summary>Перший автор: знає всі правила.</summary>
#pragma warning disable CA1822 // Сервіс навмисно звичайний клас, як у більшості проєктів.
public class BookingService
{
    public string Book(AnemicSession session, MemberId member)
    {
        if (session.IsCancelled)
        {
            throw new InvalidOperationException("Заняття скасовано");
        }

        if (session.Booked.Contains(member))
        {
            throw new InvalidOperationException("Уже записаний");
        }

        if (session.Booked.Count < session.Capacity)
        {
            session.Booked.Add(member);
            return "booked";
        }

        session.Waitlist.Add(member);
        return "waitlisted";
    }
}

/// <summary>Другий автор, через пів року: про перше місце не знав.</summary>
public class QuickBookingService
{
    public void BookWalkIn(AnemicSession session, MemberId member) => session.Booked.Add(member);
}
