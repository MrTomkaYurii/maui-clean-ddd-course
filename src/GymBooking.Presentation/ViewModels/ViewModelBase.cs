using CommunityToolkit.Mvvm.ComponentModel;

namespace GymBooking.Presentation.ViewModels;

/// <summary>
/// Базовий клас для всіх ViewModels. ObservableObject з CommunityToolkit.Mvvm
/// реалізує INotifyPropertyChanged, а атрибут [ObservableProperty] генерує властивості.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    public bool IsNotBusy => !IsBusy;
}
