namespace Basics.Step17;

// Варіант В: заняття і лист очікування в різних контекстах.
public class Session(int capacity)
{
    public List<string> Booked { get; } = [];
    public bool HasFreePlace => Booked.Count < capacity;
}

public class WaitlistService
{
    private readonly Queue<string> _waiting = [];

    public void Join(string member) => _waiting.Enqueue(member);

    /// <summary>Дізнається про скасування з повідомлення, тобто вже після нього.</summary>
    public void OnBookingCancelled(Session session)
    {
        if (session.HasFreePlace && _waiting.TryDequeue(out var next))
        {
            session.Booked.Add(next);
        }
    }
}
