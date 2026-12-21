using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Presentation.Formatting;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>Як позначити заняття в розкладі. Сторінка зіставляє кожному варіанту колір і значок.</summary>
public enum SessionBadge
{
    Open,
    Full,
    InProgress,
    Completed,
    Cancelled,
}

/// <summary>
/// Картка заняття в розкладі. Незмінна: після кожного завантаження розклад отримує нові картки,
/// тож стежити за змінами окремих властивостей не потрібно. Усі тексти готові до показу,
/// і XAML не містить жодної логіки, тільки прив'язки.
/// </summary>
public sealed class SessionCardViewModel
{
    public SessionCardViewModel(SessionSummaryDto dto, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Id = dto.Id;
        Title = dto.Title;
        TimeRange = time.TimeRange(dto.Start, dto.End);
        StartTime = time.ToStudio(dto.Start).ToString("HH:mm", StudioFormat.Culture);
        EndTime = "до " + time.ToStudio(dto.End).ToString("HH:mm", StudioFormat.Culture);
        Details = $"{dto.TrainerName} · {dto.HallName}";
        Occupancy = $"{dto.Occupied} з {dto.Capacity}";
        FillRatio = dto.Capacity == 0 ? 0 : Math.Clamp((double)dto.Occupied / dto.Capacity, 0, 1);
        Badge = BadgeOf(dto);
        BadgeText = Badge switch
        {
            SessionBadge.Open => $"Вільно: {StudioFormat.Plural(dto.Capacity - dto.Occupied, "місце", "місця", "місць")}",
            SessionBadge.Full => dto.Waitlisted > 0 ? $"Повне · у черзі {dto.Waitlisted}" : "Повне",
            SessionBadge.InProgress => "Іде зараз",
            SessionBadge.Completed => "Завершено",
            SessionBadge.Cancelled => "Скасовано",
            _ => string.Empty,
        };
        AccessibleDescription = $"{Title}, {TimeRange}, {dto.TrainerName}, {dto.HallName}. {BadgeText}. Записано {Occupancy}.";
    }

    public Guid Id { get; }

    public string Title { get; }

    public string TimeRange { get; }

    public string StartTime { get; }


    /// <summary>«до 19:00»: вміщується у вузьку колонку часу картки, де «18:00–19:00» переносилося б.</summary>

    public string EndTime { get; }

    /// <summary>«Олена Коваль · Зал 1».</summary>
    public string Details { get; }

    /// <summary>«8 з 10».</summary>
    public string Occupancy { get; }

    /// <summary>Заповненість від 0 до 1 для смужки прогресу.</summary>
    public double FillRatio { get; }

    public SessionBadge Badge { get; }

    public string BadgeText { get; }

    public bool IsCancelled => Badge == SessionBadge.Cancelled;

    /// <summary>Одне речення для читача екрана замість окремих фрагментів картки.</summary>
    public string AccessibleDescription { get; }

    private static SessionBadge BadgeOf(SessionSummaryDto dto) => dto.Status switch
    {
        SessionStatus.Cancelled => SessionBadge.Cancelled,
        SessionStatus.Completed => SessionBadge.Completed,
        SessionStatus.InProgress => SessionBadge.InProgress,
        _ when dto.Occupied >= dto.Capacity => SessionBadge.Full,
        _ => SessionBadge.Open,
    };
}
