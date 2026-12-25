using System.Text.Json;

namespace Todo.Core;

/// <summary>Справи в одному файлі JSON. Для сотні рядків досить, для студії вже ні.</summary>
public sealed class JsonTodoStore(string path) : ITodoStore
{
    private List<TodoItem>? _items;

    public async Task<IReadOnlyList<TodoItem>> LoadAsync(CancellationToken ct = default)
    {
        if (_items is not null) return _items;
        if (!File.Exists(path)) return _items = [];

        try
        {
            await using var file = File.OpenRead(path);
            _items = await JsonSerializer.DeserializeAsync<List<TodoItem>>(file, cancellationToken: ct);
            return _items ??= [];
        }
        catch (JsonException broken)
        {
            throw new IOException("Файл зі справами пошкоджено.", broken);
        }
    }

    public async Task<TodoItem> AddAsync(string title, DateOnly? due, CancellationToken ct = default)
    {
        await LoadAsync(ct);
        var last = _items!.Select(i => i.Id).DefaultIfEmpty().Max();
        var item = new TodoItem(last + 1, title, due);
        _items!.Add(item);
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(_items), ct);
        return item;
    }

    public async Task<IReadOnlyList<TodoItem>> SearchAsync(string text, CancellationToken ct = default)
    {
        var all = await LoadAsync(ct);
        return [.. all.Where(i => i.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase))];
    }
}
