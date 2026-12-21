namespace GymBooking.Maui;

/// <summary>
/// Застосунок лише створює вікно з оболонкою. Підготовка бази, яка в лекції 5 жила в OnStart,
/// переїхала на екран запуску (<see cref="Views.Startup.StartupPage"/>): там людина бачить прогрес
/// і може повторити спробу, а помилка не зникає в журналі.
/// </summary>
public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly AppShell _shell;

    public App(AppShell shell)
    {
        InitializeComponent();
        _shell = shell;
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(_shell);
}
