using CommunityToolkit.Mvvm.ComponentModel;

namespace Todo.Core;

/// <summary>Пошук під час набору: пауза, скасування, лише остання відповідь.</summary>
public sealed partial class SearchViewModel(ITodoStore store, TimeProvider time) : ObservableObject
{
    private CancellationTokenSource? _current;

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<TodoItem> Found { get; private set; } = [];

    /// <summary>Останній пошук. Потрібен тестові, щоб дочекатися кінця.</summary>
    public Task Running { get; private set; } = Task.CompletedTask;

    partial void OnTextChanged(string value)
    {
        _current?.Cancel();
        _current = new CancellationTokenSource();
        Running = SearchAsync(value, _current.Token);
    }

    private async Task SearchAsync(string text, CancellationToken ct)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), time, ct);
            var found = await store.SearchAsync(text, ct);
            ct.ThrowIfCancellationRequested();
            Found = found;
        }
        catch (OperationCanceledException)
        {
            // Людина вже набрала щось інше: ця відповідь нікому не потрібна.
        }
    }
}
