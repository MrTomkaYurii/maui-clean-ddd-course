using GymBooking.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Presentation;

/// <summary>Реєстрація ViewModels.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddTransient<MainViewModel>();
        return services;
    }
}
