using GymBooking.Application;
using GymBooking.Infrastructure;
using GymBooking.Presentation;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui;

/// <summary>Корінь композиції: єдине місце, яке знає про всі шари.</summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services
            .AddApplication()
            .AddInfrastructure()
            .AddPresentation()
            .AddTransient<SchedulePage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
