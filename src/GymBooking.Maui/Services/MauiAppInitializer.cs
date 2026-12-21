using Microsoft.Extensions.DependencyInjection;
using GymBooking.Infrastructure.Persistence;
using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>
/// Підготовка застосунку під час запуску: міграції й недоставлені події (лекція 5, розділ 2.6),
/// потім демонстраційні дані, якщо база порожня. Викликає екран запуску, а не App.OnStart:
/// так людина бачить прогрес і може повторити спробу після помилки.
/// </summary>
internal sealed class MauiAppInitializer(IServiceScopeFactory scopes, DemoStudioSeeder seeder) : IAppInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        // Ініціалізатор бази — scoped-сервіс (він тримає DbContext), тому беремо окрему область.
        await using (var scope = scopes.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
        }

        // Навчальний застосунок відкривається з наповненим розкладом. У лекції 7 цей крок
        // вимикається для релізної збірки, щоб справжня студія не отримала вигаданих клієнтів.
        await seeder.SeedIfEmptyAsync(cancellationToken);
    }
}
