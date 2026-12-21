using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui;

public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<App> _logger;

    public App(IServiceScopeFactory scopes, ILogger<App> logger)
    {
        InitializeComponent();
        _scopes = scopes;
        _logger = logger;
    }

    protected override Window CreateWindow(IActivationState? activationState)
        => new(new AppShell());

    /// <summary>
    /// Під час запуску застосовуємо нові міграції і дозавантажуємо події з outbox (лекція 5, розділ 2.6).
    /// Ініціалізатор — scoped-сервіс, а App живе весь час роботи, тому беремо окрему область.
    /// У лекції 6 цей крок переїде на екран запуску зі станом «завантаження» і повідомленням про помилку.
    /// </summary>
    protected override async void OnStart()
    {
        base.OnStart();
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }
        catch (Exception ex)
        {
            // async void не має кому передати виняток: без перехоплення застосунок просто закрився б.
            _logger.LogError(ex, "Не вдалося підготувати базу даних");
        }
    }
}
