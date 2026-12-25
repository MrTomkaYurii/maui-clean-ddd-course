using Todo.Core;
using Todo.App.Pages;

namespace Todo.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        var file = Path.Combine(FileSystem.AppDataDirectory, "todo.json");
        builder.Services
            .AddSingleton<ITodoStore>(new JsonTodoStore(file))
            .AddSingleton(TimeProvider.System)
            .AddSingleton<INavigator, ShellNavigator>()
            .AddSingleton<IDialogs, PageDialogs>()
            .AddTransient<TodoListViewModel>().AddTransient<TodoListPage>()
            .AddTransient<NewTodoViewModel>().AddTransient<NewTodoPage>();

        return builder.Build();
    }
}
