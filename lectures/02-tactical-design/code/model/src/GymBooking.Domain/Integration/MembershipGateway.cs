using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Integration;

/// <summary>Антикорупційний шар: єдине місце, де зустрічаються обидві мови.</summary>
public sealed class MembershipGateway(IReadOnlyCollection<Membership.Membership> memberships) : IMembershipGateway
{
    public bool CanAttend(MemberId member, DateOnly sessionDate) =>
        memberships.Any(m => m.MemberId == member && m.CanAttendOn(sessionDate));
}
