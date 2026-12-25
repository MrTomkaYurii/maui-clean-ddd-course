using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Workshop.Step41_Button;

/// <summary>Дані студії в пам'яті: доки їх мало, вистачає двох списків.</summary>
public sealed class Studio
{
    public List<ClassSession> Sessions { get; } = [];

    public List<MembershipAggregate> Memberships { get; } = [];
}
