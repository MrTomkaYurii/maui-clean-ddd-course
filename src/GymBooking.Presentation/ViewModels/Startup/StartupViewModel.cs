using CommunityToolkit.Mvvm.Input;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Startup;

/// <summary>
/// Екран запуску: готує базу (міграції, недоставлені події) і переходить до розкладу.
/// Спершу цей крок жив в App.OnStart і про помилку знав лише журнал. Тепер людина бачить,
/// що відбувається, а якщо підготовка не вдалася, отримує пояснення і кнопку повтору.
/// </summary>
public sealed partial class StartupViewModel(
    IAppInitializer initializer,
    IStudioAccount account,
    INavigator navigator,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors)
{
    private bool _started;

    public string LoadingText { get; } = "Готуємо розклад студії…";

    /// <summary>Сторінка викликає це, коли з'являється. Повторна поява нічого не запускає.</summary>
    [RelayCommand]
    private async Task StartAsync()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        await InitializeAsync();
    }

    [RelayCommand]
    private Task RetryAsync() => InitializeAsync();

    private async Task InitializeAsync()
    {
        State = PageState.Loading;
        try
        {
            await initializer.InitializeAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Errors.Report(ex, "Startup");
            ErrorMessage = "Не вдалося підготувати базу даних. Перевірте, чи є вільне місце на пристрої, і спробуйте ще раз.";
            State = PageState.Error;
            return;
        }

        State = PageState.Content;
        await navigator.GoToAsync(account.NeedsSignIn ? Routes.SignIn : Routes.Schedule);
    }
}
