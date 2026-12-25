using System.Windows.Input;
using Todo.Core;

namespace Todo.App;

/// <summary>Одна панель на три стани: чекаємо, порожньо, не вийшло.</summary>
public partial class StateView : ContentView
{
    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(PageState), typeof(StateView), PageState.Loading,
        propertyChanged: Refresh);

    public static readonly BindableProperty ErrorTextProperty = BindableProperty.Create(
        nameof(ErrorText), typeof(string), typeof(StateView), propertyChanged: Refresh);

    public static readonly BindableProperty RetryCommandProperty = BindableProperty.Create(
        nameof(RetryCommand), typeof(ICommand), typeof(StateView));

    public StateView() => InitializeComponent();

    public PageState State
    {
        get => (PageState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string? ErrorText
    {
        get => (string?)GetValue(ErrorTextProperty);
        set => SetValue(ErrorTextProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public bool IsLoading => State == PageState.Loading;

    public bool IsError => State == PageState.Error;

    public string? Message => State switch
    {
        PageState.Loading => "Читаємо справи…",
        PageState.Empty => "Справ немає. Напишіть першу вгорі.",
        PageState.Error => ErrorText,
        _ => null,
    };

    private static void Refresh(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (StateView)bindable;
        view.OnPropertyChanged(nameof(IsLoading));
        view.OnPropertyChanged(nameof(IsError));
        view.OnPropertyChanged(nameof(Message));
    }
}
