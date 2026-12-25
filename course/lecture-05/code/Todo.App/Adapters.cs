using Todo.Core;

namespace Todo.App;

/// <summary>Перехід через Shell.</summary>
public sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route) => Shell.Current.GoToAsync(route);

    public Task BackAsync() => Shell.Current.GoToAsync("..");
}

/// <summary>Запитання через вікно поточної сторінки.</summary>
public sealed class PageDialogs : IDialogs
{
    public Task<bool> ConfirmAsync(string title, string message, string yes, string no) =>
        Shell.Current.DisplayAlertAsync(title, message, yes, no);
}
