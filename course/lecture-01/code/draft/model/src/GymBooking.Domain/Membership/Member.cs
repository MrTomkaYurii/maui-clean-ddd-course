using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Клієнт: людина, з якою студія має справу як з власником абонемента.</summary>
public class Member
{
    public MemberId Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
