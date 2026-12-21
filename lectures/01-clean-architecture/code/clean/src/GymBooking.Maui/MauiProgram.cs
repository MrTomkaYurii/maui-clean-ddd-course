using GymBooking.Application;
using GymBooking.Infrastructure;
using GymBooking.Presentation;

namespace GymBooking.Maui;

/// <summary>Корінь композиції: єдине місце, яке знає про всі шари.</summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services
            .AddApplication()
            .AddInfrastructure()
            .AddPresentation()
            .AddTransient<SchedulePage>();

        return builder.Build();
    }
}
