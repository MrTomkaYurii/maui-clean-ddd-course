using System.ComponentModel;

namespace GymBooking.Lab;

/// <summary>Властивість, яка повідомляє про свою зміну. Без бібліотек.</summary>
public class MessageViewModel : INotifyPropertyChanged
{
    private string _message = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Message
    {
        get => _message;
        set
        {
            if (_message == value)
            {
                return;
            }

            _message = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
        }
    }
}

public class PropertyChangedTests
{
    [Fact]
    public void Label_follows_the_property()
    {
        var viewModel = new MessageViewModel();
        var label = "";
        viewModel.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(MessageViewModel.Message))
            {
                label = viewModel.Message;
            }
        };

        viewModel.Message = "Запис є";

        label.ShouldBe("Запис є");
    }
}
