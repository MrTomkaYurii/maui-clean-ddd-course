using GymBooking.Application.Scheduling.Ports;
using GymBooking.Infrastructure.Scheduling;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

/// <summary>
/// Реєстрація адаптерів інфраструктури. Шари захисту між контекстами — з лекції 4;
/// DbContext, репозиторії та одиниця роботи з'являться в лекції 5.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddContextIntegration();
        return services;
    }

    /// <summary>Адаптери між контекстами окремо: тести шару застосунку підключають лише їх.</summary>
    public static IServiceCollection AddContextIntegration(this IServiceCollection services)
    {
        services.AddScoped<IMembershipGateway, MembershipGateway>();
        services.AddScoped<IMemberDirectory, MemberDirectory>();
        return services;
    }
}
