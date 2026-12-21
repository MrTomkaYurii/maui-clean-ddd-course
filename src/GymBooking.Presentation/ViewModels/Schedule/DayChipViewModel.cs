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

    public string AccessibleName { get; } = StudioFormat.LongDay(date) + (isToday ? ", сьогодні" : string.Empty);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
