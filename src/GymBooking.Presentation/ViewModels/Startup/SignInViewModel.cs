using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Startup;

/// <summary>Вхід працівника студії (лекція 6, розділ 6.11). Пароль живе лише в полі й лише до відповіді сервера.</summary>
public sealed partial class SignInViewModel(
    IStudioAccount account,
    INavigator navigator,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors), INavigationTarget
{
    [ObservableProperty]
    public partial string Login { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? FormError { get; set; }

    /// <summary>Чому людина знову тут: «Вхід застарів».</summary>
    [ObservableProperty]
    public partial string? Reason { get; set; }

    partial void OnPasswordChanged(string value) => FormError = null;

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        Reason = parameters.TryGetValue(Routes.ReasonParameter, out var value) ? value as string : null;
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        FormError = null;
        if (string.IsNullOrWhiteSpace(Login) || Password.Length == 0)
        {
            FormError = "Введіть логін і пароль.";
            return;
        }

        var signedIn = await ExecuteAsync(
            () => account.SignInAsync(Login.Trim(), Password),
            error =>
            {
                FormError = error.Message;
                return Task.CompletedTask;
            });
        if (!signedIn)
        {
            return;
        }

        Password = string.Empty;
        Reason = FormError = null;
        await navigator.GoToAsync(Routes.Schedule);
    }
}
