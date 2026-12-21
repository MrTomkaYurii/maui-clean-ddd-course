using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>
/// Адаптер навігації на Shell. ViewModels знають лише маршрути з <see cref="Routes"/>,
/// а як відбувається перехід (Shell, NavigationPage, вкладки), вирішує цей клас.
/// </summary>
internal sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null) =>
        MainThread.InvokeOnMainThreadAsync(() => parameters is null
            ? Shell.Current.GoToAsync(route)
            // ShellNavigationQueryParameters одноразові: при поверненні «Назад» Shell не передасть їх знову.
            : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters)));

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));
}
