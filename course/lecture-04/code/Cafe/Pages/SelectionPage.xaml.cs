namespace Cafe.Pages;

public partial class SelectionPage : ContentPage
{
    public SelectionPage()
    {
        InitializeComponent();
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        Total.Text = $"Разом: {e.CurrentSelection.Cast<Drink>().Sum(d => d.Price)} грн";
}
