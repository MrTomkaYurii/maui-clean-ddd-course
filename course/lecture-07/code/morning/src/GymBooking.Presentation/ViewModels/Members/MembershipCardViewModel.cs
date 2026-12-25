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
        if (dto.StartsBefore is TimeOnly time)
        {
            Visits += $", лише на заняття до {time:HH\\:mm}";
        }

        TotalVisits = dto.TotalVisits ?? 0;
        RemainingVisits = dto.RemainingVisits ?? 0;
        StatusText = dto.Status switch
        {
            MembershipStatus.Active => "Чинний",
            MembershipStatus.Upcoming => "Ще не почався",
            MembershipStatus.Frozen => $"Заморожено до {StudioFormat.ShortDate(dto.FrozenTo ?? dto.ValidTo)}",
            MembershipStatus.Exhausted => "Візити вичерпано",
            MembershipStatus.Expired => "Строк минув",
            _ => string.Empty,
        };
        CanFreeze = IsUsable && dto.FrozenFrom is null;
        AccessibleDescription = $"{PlanName}, {StatusText}, {Period}, {Visits}";
    }

    public Guid Id { get; }

    public string PlanName { get; }

    public MembershipStatus Status { get; }

    public string Period { get; }

    public string Visits { get; }

    public int TotalVisits { get; }

    public int RemainingVisits { get; }

    /// <summary>Безлімітний абонемент не має числа візитів, тож і штанги для нього немає.</summary>
    public bool HasVisitLimit => TotalVisits > 0;

    public string StatusText { get; }

    public bool IsUsable => Status is MembershipStatus.Active or MembershipStatus.Upcoming;

    /// <summary>Кнопка «Заморозити» є лише там, де дія має шанс вдатися. Остаточно вирішує домен (BR-09).</summary>
    public bool CanFreeze { get; }

    public string AccessibleDescription { get; }
}
