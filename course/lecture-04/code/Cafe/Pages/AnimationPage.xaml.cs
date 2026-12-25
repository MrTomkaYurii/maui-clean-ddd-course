namespace Cafe.Pages;

public partial class AnimationPage : ContentPage
{
    public AnimationPage()
    {
        InitializeComponent();
    }

    private async void OnServe(object? sender, EventArgs e)
    {
        await Cup.TranslateToAsync(200, 0, 900, Easing.CubicOut);        // їде праворуч
        await Task.WhenAll(Cup.ScaleToAsync(1.3, 250), Cup.RotateToAsync(15, 250));
        await Task.WhenAll(Cup.ScaleToAsync(1, 250), Cup.RotateToAsync(0, 250));
    }
}
