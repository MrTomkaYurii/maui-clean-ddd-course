namespace Cafe.Pages;

public partial class ThemePage : ContentPage
{
    public ThemePage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Application.Current!.UserAppTheme = AppTheme.Unspecified;   // слухаємо налаштування телефона
    }
}
