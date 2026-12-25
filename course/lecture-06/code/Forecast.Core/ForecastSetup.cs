using Microsoft.Extensions.DependencyInjection;

namespace Forecast.Core;

public static class ForecastSetup
{
    public static IServiceCollection AddForecast(this IServiceCollection services, Uri server)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddTransient<RetryHandler>();
        services.AddTransient<TokenHandler>();
        services.AddHttpClient<ForecastClient>(http =>
            {
                http.BaseAddress = new Uri(server, "/api/v1/");
                http.Timeout = TimeSpan.FromSeconds(15);
            })
            .AddHttpMessageHandler<RetryHandler>()
            .AddHttpMessageHandler<TokenHandler>();
        services.AddTransient<ForecastViewModel>();
        return services;
    }
}
