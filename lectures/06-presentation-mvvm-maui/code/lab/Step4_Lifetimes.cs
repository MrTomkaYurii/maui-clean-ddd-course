using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Screens.Lab.Step4;

/// <summary>Замінник контексту бази: пам'ятає, що вже прочитав, як це робить трекер змін EF Core.</summary>
public sealed class StudioContext : IDisposable
{
    private int? _tracked;

    public static int FreeInDatabase { get; set; }

    public bool Disposed { get; private set; }

    public int ReadFree() => _tracked ??= FreeInDatabase;

    public void Dispose() => Disposed = true;
}

/// <summary>Помилка: екран узяв контекст собі і тримає його, доки відкритий.</summary>
public sealed class ScreenWithContext(StudioContext context)
{
    public int Free => context.ReadFree();
}

/// <summary>Правильно: екран просить область на кожну операцію.</summary>
public sealed class ScreenWithScopes(IServiceScopeFactory scopes)
{
    public int Free
    {
        get
        {
            using var scope = scopes.CreateScope();
            return scope.ServiceProvider.GetRequiredService<StudioContext>().ReadFree();
        }
    }
}

public class LifetimeTests
{
    [Fact]
    public void Screen_that_keeps_the_context_shows_yesterday()
    {
        StudioContext.FreeInDatabase = 3;
        using var provider = Services().BuildServiceProvider();
        var captive = provider.GetRequiredService<ScreenWithContext>();
        var scoped = provider.GetRequiredService<ScreenWithScopes>();
        captive.Free.ShouldBe(3);
        scoped.Free.ShouldBe(3);

        StudioContext.FreeInDatabase = 0;         // місця розібрали

        captive.Free.ShouldBe(3);                 // полонений контекст пам'ятає старе
        scoped.Free.ShouldBe(0);
    }

    [Fact]
    public void Container_refuses_when_we_ask_it_to_check()
    {
        var error = Should.Throw<AggregateException>(() => Services().BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));

        error.Message.ShouldContain("Cannot consume scoped service");
    }

    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddScoped<StudioContext>();
        services.AddSingleton<ScreenWithContext>();
        services.AddSingleton<ScreenWithScopes>();
        return services;
    }
}
