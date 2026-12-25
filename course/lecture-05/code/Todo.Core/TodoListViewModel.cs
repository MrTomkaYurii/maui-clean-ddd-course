using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo.Core;

public enum PageState { Loading, Content, Empty, Error }

/// <summary>Екран «Мої справи».</summary>
public sealed partial class TodoListViewModel(
    ITodoStore store, INavigator navigator, IDialogs dialogs) : ObservableObject
{
    public ObservableCollection<TodoItemViewModel> Items { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string NewTitle { get; set; } = "";

    [ObservableProperty]
    public partial PageState State { get; private set; } = PageState.Loading;

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    public string LeftText => $"Лишилося: {Items.Count(i => !i.Done)}";

    private bool CanAdd => !string.IsNullOrWhiteSpace(NewTitle);

    [RelayCommand]
    private async Task LoadAsync()
    {
        State = PageState.Loading;
        try
        {
            var items = await store.LoadAsync();
            Items.Clear();
            foreach (var item in items) Show(item);
            State = Items.Count == 0 ? PageState.Empty : PageState.Content;
        }
        catch (IOException)
        {
            ErrorMessage = "Не вдалося прочитати справи. Спробуйте ще раз.";
            State = PageState.Error;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        Show(await store.AddAsync(NewTitle.Trim(), due: null));
        NewTitle = "";
        State = PageState.Content;
    }

    [RelayCommand]
    private async Task RemoveAsync(TodoItemViewModel item)
    {
        var sure = await dialogs.ConfirmAsync("Прибрати справу?", item.Title, "Прибрати", "Лишити");
        if (!sure) return;

        Items.Remove(item);
        OnPropertyChanged(nameof(LeftText));
        if (Items.Count == 0) State = PageState.Empty;
    }

    [RelayCommand]
    private Task OpenAsync(TodoItemViewModel item) => navigator.GoToAsync($"todo?id={item.Id}");

    private void Show(TodoItem item)
    {
        var row = new TodoItemViewModel(item);
        row.PropertyChanged += (_, _) => OnPropertyChanged(nameof(LeftText));
        Items.Add(row);
        OnPropertyChanged(nameof(LeftText));
    }
}
