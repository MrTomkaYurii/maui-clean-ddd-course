using CommunityToolkit.Mvvm.Input;

namespace GymBooking.Screens.Lab.Step5;

public class LateAnswerTests
{
    [Fact]
    public async Task Trusting_screen_shows_tuesday_under_wednesday()
    {
        var slow = new ManualAnswers();
        var screen = new TrustingDayScreen(slow.AskAsync);

        await AskTwoDaysAsync(screen.SelectAsync, slow);

        screen.SelectedDay.ShouldBe("середа");
        screen.Shown.ShouldBe("заняття вівторка");
    }

    [Fact]
    public async Task Versioned_screen_ignores_the_late_answer()
    {
        var slow = new ManualAnswers();
        var screen = new VersionedDayScreen(slow.AskAsync);

        await AskTwoDaysAsync(screen.SelectAsync, slow);

        screen.Shown.ShouldBe("заняття середи");
    }

    private static async Task AskTwoDaysAsync(Func<string, Task> select, ManualAnswers slow)
    {
        var tuesday = select("вівторок");
        var wednesday = select("середа");
        slow.Answer("середа", "заняття середи");       // друга відповідь прийшла першою
        slow.Answer("вівторок", "заняття вівторка");
        await Task.WhenAll(tuesday, wednesday);
    }

    /// <summary>Джерело, яке відповідає лише тоді, коли скаже тест.</summary>
    private sealed class ManualAnswers
    {
        private readonly Dictionary<string, TaskCompletionSource<string>> _pending = [];

        public Task<string> AskAsync(string day) => (_pending[day] = new TaskCompletionSource<string>()).Task;

        public void Answer(string day, string text) => _pending[day].SetResult(text);
    }
}

public class DoubleTapTests
{
    [Fact]
    public async Task Async_void_handler_books_twice()
    {
        var gate = new TaskCompletionSource();
        var bookings = 0;
        async Task BookAsync() { await gate.Task; bookings++; }

        var first = BookAsync();                       // два дотики поспіль
        var second = BookAsync();
        gate.SetResult();
        await Task.WhenAll(first, second);

        bookings.ShouldBe(2);
    }

    [Fact]
    public async Task Async_command_is_off_while_it_works()
    {
        var gate = new TaskCompletionSource();
        var bookings = 0;
        var command = new AsyncRelayCommand(async () => { await gate.Task; bookings++; });

        command.Execute(null);
        command.IsRunning.ShouldBeTrue();
        command.CanExecute(null).ShouldBeFalse();      // кнопка MAUI у цей момент сіра
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }

        gate.SetResult();
        await command.ExecutionTask!;

        bookings.ShouldBe(1);
        command.CanExecute(null).ShouldBeTrue();
    }
}
