using Todo.Core;

namespace Todo.App.Pages;

public partial class NewTodoPage : ContentPage
{
    public NewTodoPage(NewTodoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
