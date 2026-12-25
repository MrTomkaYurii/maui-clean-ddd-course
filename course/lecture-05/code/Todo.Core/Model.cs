namespace Todo.Core;

public sealed record TodoItem(int Id, string Title, DateOnly? Due = null, bool Done = false);

/// <summary>Порт сховища: звідки беруться справи, екран не знає.</summary>
public interface ITodoStore
{
    Task<IReadOnlyList<TodoItem>> LoadAsync(CancellationToken ct = default);

    Task<TodoItem> AddAsync(string title, DateOnly? due, CancellationToken ct = default);

    Task<IReadOnlyList<TodoItem>> SearchAsync(string text, CancellationToken ct = default);
}

/// <summary>Порт переходів: куди йти, знає ViewModel, а як, знає застосунок.</summary>
public interface INavigator
{
    Task GoToAsync(string route);

    Task BackAsync();
}

/// <summary>Порт запитань до людини.</summary>
public interface IDialogs
{
    Task<bool> ConfirmAsync(string title, string message, string yes, string no);
}
