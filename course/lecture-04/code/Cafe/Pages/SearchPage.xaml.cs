namespace Cafe.Pages;

public partial class SearchPage : ContentPage
{
    public SearchPage()
    {
        InitializeComponent();
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) =>
        Found.Text = "Знайдено: " + string.Join(", ", Menu.All
            .Where(d => d.Name.Contains(e.NewTextValue, StringComparison.CurrentCultureIgnoreCase))
            .Select(d => d.Name));
}
