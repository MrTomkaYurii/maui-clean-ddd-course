using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

/// <summary>Порядок дій адміністратора: спершу запитати про абонемент, потім записати.</summary>
public class Reception(IMembershipGateway memberships)
{
    public string Book(ClassSession session, MemberId member)
    {
        if (!memberships.CanAttend(member, DateOnly.FromDateTime(session.StartsAt)))
        {
            return "немає права на відвідування";
        }

        return session.Book(member) == BookingResult.Booked ? "записано" : "у листі очікування";
    }
}
