namespace Todo.App.Pages;

public partial class CodeBehindPage : ContentPage
{
    private int _count;

    public CodeBehindPage() => InitializeComponent();

    private void OnAdd(object? sender, EventArgs e)
    {
        _count++;
        CountLabel.Text = $"Зроблено справ: {_count}";
        AddButton.IsEnabled = _count < 3;
    }
}
