using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo.Core;

/// <summary>Форма нової справи. ObservableValidator реалізує INotifyDataErrorInfo.</summary>
public sealed partial class NewTodoViewModel(
    ITodoStore store, INavigator navigator, TimeProvider time) : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "Напишіть, що треба зробити.")]
    [MaxLength(60, ErrorMessage = "Коротше: до 60 символів.")]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial DateTime Due { get; set; } = time.GetLocalNow().Date;

    public string? TitleError => GetErrors(nameof(Title)).FirstOrDefault()?.ErrorMessage;

    partial void OnTitleChanged(string value)
    {
        ClearErrors(nameof(Title));
        OnPropertyChanged(nameof(TitleError));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        OnPropertyChanged(nameof(TitleError));
        if (HasErrors) return;

        await store.AddAsync(Title.Trim(), DateOnly.FromDateTime(Due));
        await navigator.BackAsync();
    }
}
