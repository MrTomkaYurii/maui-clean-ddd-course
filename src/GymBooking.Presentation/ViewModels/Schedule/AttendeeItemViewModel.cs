using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.GetSchedule;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>Рядок списку записаних на заняття з доступними діями.</summary>
public sealed class AttendeeItemViewModel
{
    public AttendeeItemViewModel(AttendeeDto dto, SessionStatus sessionStatus)
    {
        ArgumentNullException.ThrowIfNull(dto);
        MemberId = dto.MemberId;
        Name = dto.MemberName;
        Initials = InitialsOf(dto.MemberName);
        Status = dto.Status;
        // Статуси сформульовано безособово («Записано», а не «Записаний»): застосунок не знає
        // і не повинен вгадувати граматичний рід клієнта.
        StatusText = dto.Status switch
        {
            AttendeeStatus.Booked => "Записано",
            AttendeeStatus.Cancelled => "Запис скасовано",
            AttendeeStatus.CancelledLate => "Пізнє скасування",
            AttendeeStatus.CancelledByStudio => "Скасовано студією",
            AttendeeStatus.Attended => "Візит відмічено",
            AttendeeStatus.NoShow => "Неявка",
            _ => string.Empty,
        };

        var isActive = dto.Status == AttendeeStatus.Booked;

        // Екран пропонує лише ті дії, які мають сенс у цьому стані. Остаточно правила
        // (вікно відмітки BR-12, скасування до початку BR-04) перевіряє домен.
        CanCancel = isActive && sessionStatus == SessionStatus.Scheduled;
        CanMarkVisit = isActive && sessionStatus is SessionStatus.InProgress or SessionStatus.Completed;
        AccessibleDescription = $"{Name}, {StatusText}";
    }

    public Guid MemberId { get; }

    public string Name { get; }

    /// <summary>«ОШ» для кружечка-аватара.</summary>
    public string Initials { get; }

    public AttendeeStatus Status { get; }

    public string StatusText { get; }

    public bool CanCancel { get; }

    public bool CanMarkVisit { get; }

    public bool HasActions => CanCancel || CanMarkVisit;

    public string AccessibleDescription { get; }

    internal static string InitialsOf(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
}

/// <summary>Рядок листа очікування.</summary>
public sealed class WaitlistItemViewModel(WaitlistItemDto dto, bool canLeave)
{
    public Guid MemberId { get; } = dto.MemberId;

    public string Name { get; } = dto.MemberName;

    public string Initials { get; } = AttendeeItemViewModel.InitialsOf(dto.MemberName);

    public string PositionText { get; } = $"№ {dto.Position}";

    public bool CanLeave { get; } = canLeave;

    public string AccessibleDescription { get; } = $"{dto.MemberName}, {dto.Position}-й у листі очікування";
}
