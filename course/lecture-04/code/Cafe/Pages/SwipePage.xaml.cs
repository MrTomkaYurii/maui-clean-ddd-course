namespace Cafe.Pages;

public partial class SwipePage : ContentPage
{
    public SwipePage()
    {
        InitializeComponent();
    }

    private void OnRemove(object? sender, EventArgs e) => Line.Text = "Прибрано";
}
