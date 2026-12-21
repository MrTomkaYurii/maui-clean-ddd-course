using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Presentation.Formatting;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>Абонемент у картці клієнта.</summary>
public sealed class MembershipCardViewModel
{
    public MembershipCardViewModel(MembershipDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Id = dto.Id;
        PlanName = dto.PlanName;
        Status = dto.Status;
        Period = $"{StudioFormat.ShortDate(dto.ValidFrom)} – {StudioFormat.ShortDate(dto.ValidTo)}";
        Visits = dto.TotalVisits is int total
            ? $"Залишилось {dto.RemainingVisits} з {total}"
            : "Без обмеження візитів";
        VisitsRatio = dto.TotalVisits is int all && all > 0 ? (double)(dto.RemainingVisits ?? 0) / all : 1;
        StatusText = dto.Status switch
        {
            MembershipStatus.Active => "Чинний",
            MembershipStatus.Upcoming => "Ще не почався",
            MembershipStatus.Frozen => $"Заморожено до {StudioFormat.ShortDate(dto.FrozenTo ?? dto.ValidTo)}",
            MembershipStatus.Exhausted => "Візити вичерпано",
            MembershipStatus.Expired => "Строк минув",
            _ => string.Empty,
        };
        AccessibleDescription = $"{PlanName}, {StatusText}, {Period}, {Visits}";
    }

    public Guid Id { get; }

    public string PlanName { get; }

    public MembershipStatus Status { get; }

    public string Period { get; }

    public string Visits { get; }

    public double VisitsRatio { get; }

    public string StatusText { get; }

    public bool IsUsable => Status is MembershipStatus.Active or MembershipStatus.Upcoming;

    public string AccessibleDescription { get; }
}
