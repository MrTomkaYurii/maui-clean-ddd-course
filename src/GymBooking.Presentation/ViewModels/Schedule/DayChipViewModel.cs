using CommunityToolkit.Mvvm.ComponentModel;
using GymBooking.Presentation.Formatting;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>День у горизонтальній стрічці над розкладом.</summary>
public sealed partial class DayChipViewModel(DateOnly date, bool isToday) : ObservableObject
{
    public DateOnly Date { get; } = date;

    public bool IsToday { get; } = isToday;

    /// <summary>«пн».</summary>
    public string DayName { get; } = StudioFormat.DayOfWeekShort(date);

    public string DayNumber { get; } = date.Day.ToString(StudioFormat.Culture);

    /// <summary>
    /// Назва для читача екрана: «понеділок, 1 лютого, сьогодні, обрано». Вибраний день на екрані
    /// видно із заливки, а людині, яка не бачить екрана, про вибір має сказати сам текст
    /// (WCAG 2.2, критерій 4.1.2: стан елемента має бути доступний допоміжним технологіям).
    /// </summary>
    public string AccessibleName =>
        StudioFormat.LongDay(Date) + (IsToday ? ", сьогодні" : string.Empty) + (IsSelected ? ", обрано" : string.Empty);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    public partial bool IsSelected { get; set; }
}
