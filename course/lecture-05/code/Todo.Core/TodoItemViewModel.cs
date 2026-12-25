using CommunityToolkit.Mvvm.ComponentModel;

namespace Todo.Core;

/// <summary>Одна справа у списку.</summary>
public sealed partial class TodoItemViewModel(TodoItem item) : ObservableObject
{
    public int Id => item.Id;

    public string Title => item.Title;

    public DateOnly? Due => item.Due;

    [ObservableProperty]
    public partial bool Done { get; set; } = item.Done;
}
