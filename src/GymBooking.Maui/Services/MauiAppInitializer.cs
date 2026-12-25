using Microsoft.Extensions.DependencyInjection;
using GymBooking.Infrastructure.Persistence;
using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>
/// Підготовка застосунку під час запуску: міграції й недоставлені події (лекція 2, розділ 2.14),
/// потім демонстраційні дані, якщо база порожня і це навчальна збірка. Викликає екран запуску, а не App.OnStart:
/// так людина бачить прогрес і може повторити спробу після помилки.
/// </summary>
internal sealed class MauiAppInitializer(IServiceScopeFactory scopes, DemoStudioSeeder seeder, StartupOptions options) : IAppInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        // Ініціалізатор бази — scoped-сервіс (він тримає DbContext), тому беремо окрему область.
        await using (var scope = scopes.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
        }

        // Навчальна збірка відкривається з наповненим розкладом. Релізна починає з порожньої студії:
        // справжня студія не повинна отримати вигаданих клієнтів (лекція 7, розділ 7.8).
        if (options.SeedDemoData)
        {
            await seeder.SeedIfEmptyAsync(cancellationToken);
        }
    }
}
