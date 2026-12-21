using GymBooking.Application;
using GymBooking.Infrastructure;
using GymBooking.Maui.Handlers;
using GymBooking.Maui.Services;
using GymBooking.Maui.Views.Members;
using GymBooking.Maui.Views.Schedule;
using GymBooking.Maui.Views.Startup;
using GymBooking.Presentation;
using GymBooking.Presentation.Services;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        builder.UseMauiApp<App>().UseFlatInputs();

        // Файл бази лежить у закритій теці застосунку (лекція 5, розділ 2.6).
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "gymbooking.db3");

        builder.Services
            .AddApplication()
            .AddInfrastructure($"Data Source={databasePath}")
            .AddPresentation()
            .AddMauiAdapters();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    /// <summary>
    /// Адаптери портів Presentation на MAUI і самі сторінки. Перелік сторінок тут і маршрути
    /// в AppShell — дві половини однієї карти екранів.
    /// </summary>
    private static IServiceCollection AddMauiAdapters(this IServiceCollection services)
    {
        services.TryAddSingleton<INavigator, ShellNavigator>();
        services.TryAddSingleton<IDialogService, MauiDialogService>();
        services.TryAddSingleton<IErrorReporter, LoggerErrorReporter>();
        services.TryAddTransient<IAppInitializer, MauiAppInitializer>();

        services.AddSingleton<AppShell>();
        services.AddTransient<StartupPage>();
        services.AddTransient<SchedulePage>();
        services.AddTransient<SessionDetailsPage>();
        services.AddTransient<NewSessionPage>();
        services.AddTransient<MembersPage>();
        services.AddTransient<MemberPickerPage>();
        services.AddTransient<MemberDetailsPage>();
        services.AddTransient<RegisterMemberPage>();
        services.AddTransient<PurchaseMembershipPage>();
        return services;
    }
}
