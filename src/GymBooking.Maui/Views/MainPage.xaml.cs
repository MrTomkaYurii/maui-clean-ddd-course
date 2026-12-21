using GymBooking.Presentation.ViewModels;

namespace GymBooking.Maui.Views;

/// <summary>
/// Code-behind сторінки лише приймає ViewModel і ставить її як BindingContext.
/// Уся логіка живе у ViewModel, а не тут.
/// </summary>
public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
