using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GymBooking.Screens.Lab.Step1;

/// <summary>Та сама картка, яка про зміну повідомляє.</summary>
public sealed class CardByHand : INotifyPropertyChanged
{
    private int _free = 1;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Free
    {
        get => _free;
        private set
        {
            if (_free == value)
            {
                return;                              // (1) без змін, отже без події
            }

            _free = value;
            OnPropertyChanged();                     // (2) ім'я «Free» підставить компілятор
            OnPropertyChanged(nameof(FreeText));     // (3) напис обчислюється з Free
        }
    }

    public string FreeText => $"Вільно: {Free}";

    public void Book() => Free--;

    public void BookAndForget() => _free--;          // помилка: змінили поле, а не властивість

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
