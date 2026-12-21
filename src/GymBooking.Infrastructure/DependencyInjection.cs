using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

/// <summary>
/// Реєстрація адаптерів інфраструктури. DbContext, репозиторії та реалізації портів
/// з'являться в лекції 5.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        return services;
    }
}
