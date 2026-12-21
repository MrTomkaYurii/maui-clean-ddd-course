namespace GymBooking.Presentation.ViewModels;

/// <summary>
/// Тимчасова ViewModel головної сторінки скелета. У лекції 6 її замінить
/// ScheduleViewModel з розкладом занять.
/// </summary>
public sealed partial class MainViewModel : ViewModelBase
{
    public MainViewModel()
    {
        Title = "Запис до спортзалу";
    }

    public string Status { get; } = "Скелет рішення зібрано: шари Domain, Application, Infrastructure, Presentation, Maui.";
}
