using System.Collections.ObjectModel;
using GymBooking.Maui.Services;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui.Views;

/// <summary>
/// Базова сторінка: з'єднує життєвий цикл MAUI з ViewModel (лекція 5, розділ 5.14).
/// <list type="bullet">
/// <item>Shell передає параметри маршруту через <see cref="IQueryAttributable"/>; сторінка пересилає їх
/// у <see cref="INavigationTarget"/>, тож ViewModel не залежить від Shell.</item>
/// <item>Коли сторінка з'являється, вона виконує <see cref="IPageLifecycle.AppearingCommand"/>.</item>
/// </list>
/// </summary>
public abstract class ViewModelPage : ContentPage, IQueryAttributable
{
    protected ViewModelPage(object viewModel) => BindingContext = viewModel;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (BindingContext is INavigationTarget target)
        {
            target.ApplyParameters(new ReadOnlyDictionary<string, object>(query));
        }
    }

    /// <remarks>
    /// Метод викликають події, тому він має бути async void. Виняток з async void нікому повернути,
    /// і він зупинив би застосунок. ViewModel сама перехоплює помилки завантаження; тут — остання лінія захисту.
    /// </remarks>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Reload();
    }

    /// <summary>Перечитати дані екрана: він з'явився або застосунок повернувся на передній план.</summary>
    public async void Reload()
    {
        if (BindingContext is not IPageLifecycle lifecycle)
        {
            return;
        }

        try
        {
            await lifecycle.AppearingCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            // Раніше тут стояв журнал, який передавала сторінка-нащадок. Жодна сторінка його
            // не передавала, тож рядок нічого не писав. Тепер журнал береться з контейнера застосунку.
            var logger = IPlatformApplication.Current?.Services
                .GetService<ILoggerFactory>()?.CreateLogger<ViewModelPage>();
            if (logger is not null)
            {
                AppLog.PageAppearingFailed(logger, ex, GetType().Name);
            }
        }
    }
}
