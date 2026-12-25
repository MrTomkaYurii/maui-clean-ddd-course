using GymBooking.Presentation.ViewModels.Startup;

namespace GymBooking.Maui.Views.Startup;

public partial class StartupPage : ViewModelPage
{
    public StartupPage(StartupViewModel viewModel) : base(viewModel)
    {
        InitializeComponent();

        // Запуск чекає, доки сторінку показано. Асинхронні методи SQLite виконуються синхронно, тож готова база
        // відповідає одразу, і перехід на розклад починався б посеред побудови Shell. На Windows це зупиняло
        // застосунок винятком «Pending Navigations still processing». Команда сама стежить, щоб відбутися лише раз.
        Loaded += (_, _) => Dispatcher.Dispatch(() => viewModel.StartCommand.Execute(null));
    }
}
