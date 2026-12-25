using System.Text.Json;
using Forecast.Core;

namespace Forecast.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Для емулятора 10.0.2.2 це комп'ютер, на якому він запущений.
        var server = DeviceInfo.Platform == DevicePlatform.Android
            ? new Uri("http://10.0.2.2:5090")
            : new Uri("http://localhost:5090");

        builder.Services
            .AddForecast(server)
            .AddSingleton<ITokenStore, SecureTokens>()
            .AddSingleton<ILastForecast>(new LastForecastFile(FileSystem.CacheDirectory))
            .AddTransient<ForecastPage>();
        return builder.Build();
    }
}

/// <summary>Токени в сховищі системи, зашифровані ключем пристрою.</summary>
internal sealed class SecureTokens : ITokenStore
{
    public async Task<TokenPair?> LoadAsync() =>
        await SecureStorage.Default.GetAsync("tokens") is { } json
            ? JsonSerializer.Deserialize<TokenPair>(json)
            : null;

    public Task SaveAsync(TokenPair? tokens)
    {
        if (tokens is not null)
        {
            return SecureStorage.Default.SetAsync("tokens", JsonSerializer.Serialize(tokens));
        }

        SecureStorage.Default.Remove("tokens");
        return Task.CompletedTask;
    }
}

/// <summary>По файлу на місто в теці кешу: систему не засмутить, якщо вона його прибере.</summary>
internal sealed class LastForecastFile(string folder) : ILastForecast
{
    public CityForecast? Load(string city) => File.Exists(PathOf(city))
        ? JsonSerializer.Deserialize<CityForecast>(File.ReadAllText(PathOf(city)))
        : null;

    public void Save(CityForecast forecast) =>
        File.WriteAllText(PathOf(forecast.City), JsonSerializer.Serialize(forecast));

    private string PathOf(string city) =>
        Path.Combine(folder, Uri.EscapeDataString(city.Trim().ToLowerInvariant()) + ".json");
}
