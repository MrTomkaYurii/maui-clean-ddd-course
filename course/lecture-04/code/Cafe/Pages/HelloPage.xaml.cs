namespace Cafe.Pages;

public partial class HelloPage : ContentPage
{
    public HelloPage()
    {
        InitializeComponent();
    }

    private int _count;

    private void OnOrderClicked(object? sender, EventArgs e)
    {
        _count++;
        CountLabel.Text = $"Замовлено: {_count}";
    }
}
