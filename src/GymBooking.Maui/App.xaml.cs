using CommunityToolkit.Mvvm.Messaging;
using GymBooking.Maui.Views;
using GymBooking.Presentation.Services;

namespace GymBooking.Maui;

/// <summary>
/// Застосунок лише створює вікно з оболонкою. Підготовка бази, яка спершу жила в OnStart,
/// переїхала на екран запуску (<see cref="Views.Startup.StartupPage"/>): там людина бачить прогрес
/// і може повторити спробу, а помилка не зникає в журналі.
/// </summary>
public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly AppShell _shell;
    private readonly INavigator _navigator;

    public App(AppShell shell, IThemeService theme, INavigator navigator, IMessenger messenger)
    {
        InitializeComponent();
        theme.Apply(theme.Current);
        _shell = shell;
        _navigator = navigator;
        messenger.Register<App, SignedOutMessage>(this, static (app, message) => app.AskToSignIn(message.Reason));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_shell);

        // Поки застосунок лежав згорнутим, другий планшет міг змінити розклад.
        window.Resumed += (_, _) => (_shell.CurrentPage as ViewModelPage)?.Reload();
        return window;
    }

    /// <summary>Повідомлення може прийти з будь-якого потоку, а перехід робить лише головний.</summary>
    private void AskToSignIn(string reason) => Dispatcher.Dispatch(() =>
        _ = _navigator.GoToAsync(
            Routes.SignIn, new Dictionary<string, object> { [Routes.ReasonParameter] = reason }));
}
