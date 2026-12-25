using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo.Core;

/// <summary>Лічильник, який змінюється мовчки.</summary>
public sealed class SilentCounter
{
    public int Count { get; private set; }

    public void Add() => Count++;
}

/// <summary>Лічильник, який повідомляє про зміну. Усе написано руками.</summary>
public sealed class CounterByHand : INotifyPropertyChanged
{
    private int _count;

    public CounterByHand() => AddCommand = new SimpleCommand(() => Count++, () => Count < 3);

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Count
    {
        get => _count;
        private set
        {
            if (_count == value) return;

            _count = value;
            Changed();
            Changed(nameof(CountText));
            AddCommand.Refresh();
        }
    }

    public string CountText => $"Зроблено справ: {Count}";

    public SimpleCommand AddCommand { get; }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>Найпростіша команда: дія і дозвіл на неї.</summary>
public sealed class SimpleCommand(Action execute, Func<bool> canExecute) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute();

    public void Execute(object? parameter) => execute();

    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>Той самий лічильник із генератором коду.</summary>
public sealed partial class CounterViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial int Count { get; private set; }

    public string CountText => $"Зроблено справ: {Count}";

    private bool CanAdd => Count < 3;

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Count++;
}
