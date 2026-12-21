using GymBooking.Application;
using GymBooking.Infrastructure;
using GymBooking.Maui.Views;
using GymBooking.Presentation;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui;

/// <summary>
/// Composition root: єдине місце, де всі шари з'єднуються в один застосунок.
/// Порядок читається як правило залежностей ззовні всередину:
/// UI -> Presentation -> Application -> Domain, а Infrastructure підставляє реалізації портів.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services
            .AddApplication()
            .AddInfrastructure()
            .AddPresentation();

        // Сторінки теж беруться з контейнера, щоб отримувати свої ViewModels через конструктор.
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
