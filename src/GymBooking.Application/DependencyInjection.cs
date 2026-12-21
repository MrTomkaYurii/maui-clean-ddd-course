using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application;

/// <summary>
/// Реєстрація сервісів шару застосунку в контейнері залежностей.
/// Кожен шар сам знає, що в ньому є, і сам себе реєструє:
/// composition root (MauiProgram) лише викликає AddApplication().
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Обробники команд і запитів з'являться в лекції 4.
        return services;
    }
}
