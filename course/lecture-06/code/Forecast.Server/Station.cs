using System.Collections.Concurrent;

namespace Forecast.Server;

/// <summary>Внутрішня модель: у ній є те, чого назовні не показують.</summary>
public sealed record Day(
    string City, int Celsius, string Sky, DateTimeOffset MeasuredAt, string SensorSerial);

public sealed class Station(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, int> _byKey = new();
    private int _reports;

    public int ReportCount => _reports;

    public Day? Forecast(string city) => city.Trim().ToLowerInvariant() switch
    {
        "чернівці" => new("Чернівці", -2, "сніг", time.GetUtcNow(), "CV-0417"),
        "одеса" => new("Одеса", 6, "дощ", time.GetUtcNow(), "OD-0082"),
        _ => null,
    };

    /// <summary>Той самий ключ означає ту саму дію: повертаємо попередню відповідь.</summary>
    public int Accept(string key, ReportV1 report, string author) =>
        key.Length == 0
            ? Interlocked.Increment(ref _reports)
            : _byKey.GetOrAdd($"{author}/{key}", _ => Interlocked.Increment(ref _reports));
}
