using Todo.Core;

namespace Todo.Tests;

/// <summary>Сховище в пам'яті. Може «зламатися», якщо попросити.</summary>
public sealed class FakeStore(params TodoItem[] items) : ITodoStore
{
    private readonly List<TodoItem> _items = [.. items];

    public bool Broken { get; set; }

    public List<string> Searches { get; } = [];

    public Task<IReadOnlyList<TodoItem>> LoadAsync(CancellationToken ct = default) =>
        Broken
            ? throw new IOException("диск від'єднано")
            : Task.FromResult<IReadOnlyList<TodoItem>>(_items);

    public Task<TodoItem> AddAsync(string title, DateOnly? due, CancellationToken ct = default)
    {
        var item = new TodoItem(_items.Count + 1, title, due);
        _items.Add(item);
        return Task.FromResult(item);
    }

    public Task<IReadOnlyList<TodoItem>> SearchAsync(string text, CancellationToken ct = default)
    {
        Searches.Add(text);
        IReadOnlyList<TodoItem> found = [.. _items.Where(i => i.Title.Contains(text))];
        return Task.FromResult(found);
    }
}

public sealed class FakeNavigator : INavigator
{
    public List<string> Visited { get; } = [];

    public Task GoToAsync(string route)
    {
        Visited.Add(route);
        return Task.CompletedTask;
    }

    public Task BackAsync() => GoToAsync("..");
}

public sealed class FakeDialogs(bool answer) : IDialogs
{
    public Task<bool> ConfirmAsync(string title, string message, string yes, string no) =>
        Task.FromResult(answer);
}
