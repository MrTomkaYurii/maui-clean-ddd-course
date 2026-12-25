namespace Cafe.Pages;

public partial class PopupPage : ContentPage
{
    public PopupPage()
    {
        InitializeComponent();
    }

    private void OnOpen(object? sender, EventArgs e) => Sheet.IsVisible = true;

    private void OnClose(object? sender, EventArgs e) => Sheet.IsVisible = false;
}
