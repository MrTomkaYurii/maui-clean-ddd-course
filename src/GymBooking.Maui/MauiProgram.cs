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

        // Файл бази лежить у закритій теці застосунку: її не бачать інші застосунки,
        // і система видаляє її разом із застосунком (лекція 5, розділ 2.6).
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "gymbooking.db3");

        // Порядок важливий: AddInfrastructure заміняє обробник розкладу з AddApplication
        // на модель читання з проєкцією в SQL, тож іде після нього.
        builder.Services
            .AddApplication()
            .AddInfrastructure($"Data Source={databasePath}")
            .AddPresentation();

        // Сторінки теж беруться з контейнера, щоб отримувати свої ViewModels через конструктор.
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
