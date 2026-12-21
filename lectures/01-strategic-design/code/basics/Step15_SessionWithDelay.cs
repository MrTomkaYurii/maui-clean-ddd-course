namespace Basics.Step15;

/// <summary>Скасування і переведення з черги рознесені в часі.</summary>
public class SessionWithDelay(int capacity)
{
    public List<string> Booked { get; } = [];
    public List<string> Waitlist { get; } = [];

    public void Book(string member)
    {
        if (Booked.Count < capacity)
        {
            Booked.Add(member);
        }
        else
        {
            Waitlist.Add(member);
        }
    }

    public void Cancel(string member) => Booked.Remove(member);

    /// <summary>Викличуть колись: за хвилину, після перерви, завтра.</summary>
    public void PromoteFromWaitlist()
    {
        if (Booked.Count < capacity && Waitlist.Count > 0)
        {
            Booked.Add(Waitlist[0]);
            Waitlist.RemoveAt(0);
        }
    }
}
