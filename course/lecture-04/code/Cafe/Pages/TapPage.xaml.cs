namespace Cafe.Pages;

public partial class TapPage : ContentPage
{
    public TapPage()
    {
        InitializeComponent();
    }

    private void OnTapped(object? sender, TappedEventArgs e) => Hint.Text = "Один дотик";

    private void OnDoubleTapped(object? sender, TappedEventArgs e) => Hint.Text = "Подвійний дотик";
}
