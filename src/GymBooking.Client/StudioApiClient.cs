using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Client;

/// <summary>Єдине місце, де відповідь HTTP стає <see cref="Result"/>. Дзеркало ResultHttp на сервері.</summary>
public sealed class StudioApiClient(IHttpClientFactory clients)
{
    public const string HttpName = "studio";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<Result<T>> GetAsync<T>(string path, CancellationToken ct) =>
        AskAsync<T>(HttpMethod.Get, path, body: null, ct);

    public Task<Result<T>> PostAsync<T>(string path, object body, CancellationToken ct) =>
        AskAsync<T>(HttpMethod.Post, path, body, ct);

    /// <summary>Дія без значення у відповіді: сервер каже 204.</summary>
    public async Task<Result> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var (response, error) = await ExchangeAsync(method, path, body, ct);
        using (response)
        {
            return error ?? Result.Success();
        }
    }

    private async Task<Result<T>> AskAsync<T>(
        HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var (response, error) = await ExchangeAsync(method, path, body, ct);
        using (response)
        {
            return error is not null
                ? error
                : (await response!.Content.ReadFromJsonAsync<T>(Json, ct))!;
        }
    }

    private async Task<(HttpResponseMessage? Response, Error? Error)> ExchangeAsync(
        HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = body is null ? null : JsonContent.Create(body, options: Json);
        try
        {
            var response = await clients.CreateClient(HttpName).SendAsync(request, ct);
            return (response, response.IsSuccessStatusCode ? null : await ReadErrorAsync(response, ct));
        }
        catch (HttpRequestException ex) when (NeverSent(ex))
        {
            return (null, ApiErrors.Offline);
        }
        catch (HttpRequestException)
        {
            return (null, Lost(method));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return (null, Lost(method));   // минув час очікування, а не людина передумала
        }
    }

    /// <summary>Читання без відповіді нічого не змінило. Запис міг змінити.</summary>
    private static Error Lost(HttpMethod method) =>
        method == HttpMethod.Get ? ApiErrors.Offline : ApiErrors.Unknown;

    private static bool NeverSent(HttpRequestException ex) => ex.HttpRequestError
        is HttpRequestError.ConnectionError
        or HttpRequestError.NameResolutionError
        or HttpRequestError.SecureConnectionError;

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized: return ApiErrors.SignedOut;
            case HttpStatusCode.Forbidden: return ApiErrors.Forbidden;
            case >= HttpStatusCode.InternalServerError: return ApiErrors.Server;
        }

        var problem = await ReadProblemAsync(response, ct);
        return response.StatusCode == HttpStatusCode.Conflict
            ? throw new ConcurrencyConflictException(problem.Message)
            : problem;
    }

    internal static async Task<Error> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(Json, ct);
            return problem?.Detail is { Length: > 0 } text
                ? new Error(problem.Code ?? $"Http.{(int)response.StatusCode}", text)
                : ApiErrors.Server;
        }
        catch (JsonException)
        {
            return ApiErrors.Server;   // сторінка проксі або чужого Wi-Fi замість нашої відповіді
        }
    }
}
