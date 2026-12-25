using Todo.Core;

namespace Todo.App.Pages;

public partial class SilentPage : ContentPage
{
    public SilentPage() => InitializeComponent();

    private void OnAdd(object? sender, EventArgs e) => ((SilentCounter)BindingContext).Add();
}
