using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Заняття: групове тренування в конкретний час з обмеженою кількістю місць.</summary>
public class ClassSession
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }

    public List<MemberId> Booked { get; } = [];
    public List<MemberId> Waitlist { get; } = [];

    /// <summary>I1: записаних не більше, ніж місць. Зайвий клієнт стає в чергу.</summary>
    public BookingResult Book(MemberId member)
    {
        if (Booked.Count < Capacity)
        {
            Booked.Add(member);
            return BookingResult.Booked;
        }

        Waitlist.Add(member);
        return BookingResult.Waitlisted;
    }

    /// <summary>I4: звільнене місце одразу отримує перший у черзі.</summary>
    public void Cancel(MemberId member)
    {
        if (!Booked.Remove(member))
        {
            Waitlist.Remove(member);
            return;
        }

        if (Waitlist.Count > 0)
        {
            Booked.Add(Waitlist[0]);
            Waitlist.RemoveAt(0);
        }
    }
}
