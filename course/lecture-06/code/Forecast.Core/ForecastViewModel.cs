using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Forecast.Core;

/// <summary>Останній відомий прогноз на диску. Старе число з датою краще за порожній екран.</summary>
public interface ILastForecast
{
    CityForecast? Load(string city);

    void Save(CityForecast forecast);
}

public sealed partial class ForecastViewModel(ForecastClient client, ILastForecast last) : ObservableObject
{
    [ObservableProperty]
    public partial string City { get; set; } = "Чернівці";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasForecast), nameof(Temperature), nameof(Sky))]
    public partial CityForecast? Forecast { get; set; }

    /// <summary>Чому показано саме це: дані старі, міста немає, немає зв'язку.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string? Notice { get; set; }

    public bool HasForecast => Forecast is not null;

    public bool HasNotice => Notice is not null;

    public string Temperature => Forecast is { } f ? $"{f.Celsius:+0;−0;0}°" : "";

    public string Sky => Forecast?.Sky ?? "";

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task LoadAsync(CancellationToken ct)
    {
        var answer = await client.GetAsync(City, ct);
        if (answer.Value is { } fresh)
        {
            Forecast = fresh;
            Notice = null;
            last.Save(fresh);
            return;
        }

        var failure = answer.Failure!;
        Forecast = failure.Kind is Trouble.Offline or Trouble.Server ? last.Load(City) : null;
        Notice = Forecast is { } old
            ? $"Дані за {old.MeasuredAt.ToLocalTime():HH:mm}. {failure.Text}"
            : failure.Text;
    }
}
