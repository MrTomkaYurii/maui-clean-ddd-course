using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Forecast.Core;

// Власні класи клієнта: зайві поля відповіді він пропустить, нові не помітить.
public sealed record CityForecast(string City, int Celsius, string Sky, DateTimeOffset MeasuredAt);

public sealed record ReportNumber(int Number);

internal sealed record Problem(string? Detail, string? Code);

/// <summary>Типізований клієнт: решта програми бачить методи, а не адреси й коди.</summary>
public sealed class ForecastClient(HttpClient http)
{
    public Task<Answer<CityForecast>> GetAsync(string city, CancellationToken ct = default) =>
        AskAsync<CityForecast>(
            new HttpRequestMessage(HttpMethod.Get, $"forecast/{Uri.EscapeDataString(city)}"), ct);

    /// <param name="key">Один на дію людини, а не на спробу: з ним повтор безпечний.</param>
    public Task<Answer<ReportNumber>> ReportAsync(
        string city, int celsius, Guid key, CancellationToken ct = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "reports")
        {
            Content = JsonContent.Create(new { city, celsius }),
        };
        request.Headers.Add("Idempotency-Key", key.ToString());
        return AskAsync<ReportNumber>(request, ct);
    }

    private async Task<Answer<T>> AskAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        {
            try
            {
                using var response = await http.SendAsync(request, ct);
                return response.IsSuccessStatusCode
                    ? (await response.Content.ReadFromJsonAsync<T>(ct))!
                    : await ReadFailureAsync(response, ct);
            }
            catch (HttpRequestException ex)
            {
                return Classify(ex, request.Method);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Lost(request.Method);   // минув Timeout, а не людина передумала
            }
        }
    }

    private static Failure Classify(HttpRequestException ex, HttpMethod method) =>
        ex.HttpRequestError
            is HttpRequestError.ConnectionError
            or HttpRequestError.NameResolutionError
            ? new(Trouble.Offline, "Немає зв'язку. Перевірте інтернет.")
            : Lost(method);

    private static Failure Lost(HttpMethod method) => method == HttpMethod.Get
        ? new(Trouble.Offline, "Відповідь не надійшла. Спробуйте ще раз.")
        : new(Trouble.Unknown, "Відповідь не надійшла. Повідомлення могло дійти.");

    private static async Task<Failure> ReadFailureAsync(
        HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return new(Trouble.SignedOut, "Увійдіть ще раз.");
        }

        if (response.StatusCode >= HttpStatusCode.InternalServerError)
        {
            return new(Trouble.Server, "Сервер не впорався. Ми вже знаємо, спробуйте пізніше.");
        }

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(ct);
            return new(Trouble.Refused, problem?.Detail ?? "Сервер відмовив.", problem?.Code);
        }
        catch (JsonException)
        {
            return new(Trouble.Server, "Відповів не наш сервер. Чи не сторінка входу Wi-Fi?");
        }
    }
}
