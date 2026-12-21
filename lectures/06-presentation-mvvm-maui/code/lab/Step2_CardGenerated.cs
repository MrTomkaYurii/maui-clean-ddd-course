using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GymBooking.Screens.Lab.Step2;

/// <summary>Те саме, що CardByHand, але службовий код дописує генератор.</summary>
public sealed partial class CardGenerated : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FreeText))]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    public partial int Free { get; set; } = 1;

    public string FreeText => $"Вільно: {Free}";

    [RelayCommand(CanExecute = nameof(HasFreePlace))]
    private void Book() => Free--;

    private bool HasFreePlace() => Free > 0;
}
