using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>Рядок у списку клієнтів.</summary>
public sealed class MemberRowViewModel(MemberSummaryDto dto)
{
    public Guid Id { get; } = dto.Id;

    public string Name { get; } = dto.Name;

    public string Phone { get; } = PhoneFormat.Pretty(dto.Phone);

    public string Initials { get; } = AttendeeItemViewModel.InitialsOf(dto.Name);

    public string AccessibleDescription { get; } = $"{dto.Name}, телефон {PhoneFormat.Pretty(dto.Phone)}";
}
