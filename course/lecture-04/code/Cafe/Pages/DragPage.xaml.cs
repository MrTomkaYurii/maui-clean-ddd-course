namespace Cafe.Pages;

public partial class DragPage : ContentPage
{
    public DragPage()
    {
        InitializeComponent();
    }

    private void OnDragStarting(object? sender, DragStartingEventArgs e) => e.Data.Text = "Капучино";

    private async void OnDrop(object? sender, DropEventArgs e) =>
        Tray.Text = $"На таці: {await e.Data.GetTextAsync()}";
}
