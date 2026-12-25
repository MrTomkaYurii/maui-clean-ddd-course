namespace Cafe.Pages;

public partial class RefreshPage : ContentPage
{
    public RefreshPage()
    {
        InitializeComponent();
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await Task.Delay(TimeSpan.FromSeconds(8));   // тут був би запит до сервера
        Pull.IsRefreshing = false;
    }
}
