namespace Todo.App.Pages;

public partial class FormatPage : ContentPage
{
    public FormatPage()
    {
        InitializeComponent();
        var tomorrow = DateOnly.FromDateTime(DateTime.Today).AddDays(1);
        BindingContext = new SampleTodo("Здати лабораторну", tomorrow, Note: null);
    }
}
