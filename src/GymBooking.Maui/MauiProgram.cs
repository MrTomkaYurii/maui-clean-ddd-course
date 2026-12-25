using GymBooking.Application;
using GymBooking.Client;
using GymBooking.Infrastructure;
using GymBooking.Infrastructure.Diagnostics;
using GymBooking.Maui.Handlers;
using GymBooking.Maui.Services;
using GymBooking.Maui.Views.Members;
using GymBooking.Maui.Views.Schedule;
using GymBooking.Maui.Views.Startup;
using GymBooking.Maui.Views.Studio;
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
        builder.UseMauiApp<App>().UseFlatInputs().ConfigureFonts(fonts =>
        {
            // Псевдоніми, на які посилаються стилі. Ліцензія шрифтів: docs/SofiaSans-OFL.txt.
            fonts.AddFont("SofiaSans-Regular.ttf", "SofiaSans");
            fonts.AddFont("SofiaSans-Bold.ttf", "SofiaSansBold");
            fonts.AddFont("SofiaSansExtraCondensed-ExtraBold.ttf", "SofiaSansScore");
        });

        // Файл бази лежить у закритій теці застосунку (лекція 2, розділ 2.14).
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "gymbooking.db3");

        // Журнал на пристрої (лекція 7, розділ 7.8). У навчальній збірці пишемо й інформаційні записи,
        // у релізній лише попередження і помилки. Повідомлення EF Core нижче попереджень не потрібні ніде:
        // це текст SQL-команд, і він заповнив би журнал за хвилину.
        var fileLog = new FileLog(new FileLogOptions(Path.Combine(FileSystem.AppDataDirectory, "logs"))
        {
            MinimumLevel = BuildFlags.Debug ? LogLevel.Information : LogLevel.Warning,
        });
        builder.Logging.AddProvider(fileLog);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services
            .AddApplication()
            .AddInfrastructure($"Data Source={databasePath}")
            .AddPresentation()
            .AddMauiAdapters(fileLog);

        // З адресою сервера ті самі екрани працюють через мережу (лекція 6, розділ 6.7). Реєстрація йде останньою,
        // бо замінює локальні відповіді на порти ISender, IStudioAccount та IAppInitializer.
        if (BuildFlags.StudioServer is { } server)
        {
            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddStudioServer(server);
        }

        var app = builder.Build();
        WatchUnhandledExceptions(app.Services);
        return app;
    }

    /// <summary>
    /// Остання лінія: виняток, який не перехопила жодна ViewModel. Запис у файл синхронний,
    /// тож він встигає потрапити на диск до того, як система зупинить процес.
    /// </summary>
    private static void WatchUnhandledExceptions(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("GymBooking.Maui.App");
        AppLog.Started(logger, AppInfo.Current.VersionString, AppInfo.Current.BuildString);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                AppLog.UnhandledException(logger, ex);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.UnobservedTaskException(logger, e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>
    /// Адаптери портів Presentation на MAUI і самі сторінки. Перелік сторінок тут і маршрути
    /// в AppShell — дві половини однієї карти екранів.
    /// </summary>
    private static IServiceCollection AddMauiAdapters(this IServiceCollection services, FileLog fileLog)
    {
        services.AddSingleton(fileLog);
        services.AddSingleton(new StartupOptions(SeedDemoData: BuildFlags.DemoData));
        services.TryAddSingleton<IAppVersion, MauiAppVersion>();
        services.TryAddSingleton<IThemeService, MauiThemeService>();
        services.TryAddSingleton<IDiagnostics, MauiDiagnostics>();
        services.TryAddSingleton<INavigator, ShellNavigator>();
        services.TryAddSingleton<IDialogService, MauiDialogService>();
        services.TryAddSingleton<IErrorReporter, LoggerErrorReporter>();
        services.TryAddTransient<IAppInitializer, MauiAppInitializer>();

        services.AddSingleton<AppShell>();
        services.AddTransient<StartupPage>();
        services.AddTransient<SignInPage>();
        services.AddTransient<SchedulePage>();
        services.AddTransient<SessionDetailsPage>();
        services.AddTransient<NewSessionPage>();
        services.AddTransient<MembersPage>();
        services.AddTransient<MemberPickerPage>();
        services.AddTransient<MemberDetailsPage>();
        services.AddTransient<RegisterMemberPage>();
        services.AddTransient<PurchaseMembershipPage>();
        services.AddTransient<FreezeMembershipPage>();
        services.AddTransient<StudioPage>();
        services.AddTransient<NewTrainerPage>();
        services.AddTransient<NewHallPage>();
        return services;
    }
}
