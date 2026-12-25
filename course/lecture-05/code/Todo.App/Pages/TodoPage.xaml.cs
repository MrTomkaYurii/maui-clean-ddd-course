namespace Todo.App.Pages;

public partial class TodoPage : ContentPage, IQueryAttributable
{
    public TodoPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Number.Text = $"Справа № {query["id"]}";
}
