using Todo.App.Pages;

namespace Todo.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("todo", typeof(TodoPage));
        Routing.RegisterRoute("new", typeof(NewTodoPage));
    }
}
