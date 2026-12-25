using GymBooking.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GymBooking.Client;

public static class DependencyInjection
{
    /// <summary>
    /// Замінює локальне ядро сервером. Викликати після <c>AddPresentation()</c>.
    /// Токени зберігає <see cref="ITokenStore"/>, його реєструє застосунок.
    /// </summary>
    public static IServiceCollection AddStudioServer(this IServiceCollection services, Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var api = new Uri(address, "/api/");

        services.AddSingleton<StudioAccount>();
        services.Replace(ServiceDescriptor.Singleton<IStudioAccount>(
            p => p.GetRequiredService<StudioAccount>()));
        services.AddTransient<BearerHandler>();
        services.AddTransient<RetryReadsHandler>();

        services.AddHttpClient(StudioAccount.HttpName, http => Configure(http, api));
        services.AddHttpClient(StudioApiClient.HttpName, http => Configure(http, api))
            .AddHttpMessageHandler<BearerHandler>()
            .AddHttpMessageHandler<RetryReadsHandler>();

        services.AddSingleton<StudioApiClient>();
        services.Replace(ServiceDescriptor.Singleton<ISender, HttpSender>());
        services.Replace(ServiceDescriptor.Transient<IAppInitializer, ServerAppInitializer>());
        return services;
    }

    private static void Configure(HttpClient http, Uri address)
    {
        http.BaseAddress = address;
        http.Timeout = TimeSpan.FromSeconds(15);
    }
}

/// <summary>Готувати базу не треба, вона на сервері. Лишається згадати, хто входив минулого разу.</summary>
internal sealed class ServerAppInitializer(StudioAccount account) : IAppInitializer
{
    public Task InitializeAsync(CancellationToken cancellationToken = default) => account.RestoreAsync();
}
