namespace GymBooking.Steps.Step21;

/// <summary>Перша багата версія: стан змінюється лише через методи, і кожен метод сам перевіряє правило.</summary>
public class GuardedSession
{
    private readonly List<MemberId> _booked = [];
    private readonly List<MemberId> _waitlist = [];

    public GuardedSession(int capacity)
    {
        if (capacity is < 1 or > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Місткість від 1 до 50.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public int BookedCount => _booked.Count;

    public int WaitlistCount => _waitlist.Count;

    public bool Book(MemberId member)
    {
        if (_booked.Contains(member) || _waitlist.Contains(member))
        {
            throw new InvalidOperationException("Клієнт уже записаний або стоїть у черзі.");
        }

        var target = _booked.Count < Capacity ? _booked : _waitlist;
        target.Add(member);
        return target == _booked;
    }
}
