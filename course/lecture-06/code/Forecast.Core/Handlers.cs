using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Forecast.Core;

public sealed record TokenPair(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);

/// <summary>Де токени переживають закриття застосунку: на телефоні це SecureStorage.</summary>
public interface ITokenStore
{
    Task<TokenPair?> LoadAsync();

    Task SaveAsync(TokenPair? tokens);
}

/// <summary>Повторює читання і ті записи, що мають ключ.</summary>
public sealed class RetryHandler(TimeProvider time) : DelegatingHandler
{
    private static readonly TimeSpan[] Pauses =
        [TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        foreach (var pause in IsRepeatable(request) ? Pauses : [])
        {
            try
            {
                var response = await base.SendAsync(request, ct);
                if (response.StatusCode is not (HttpStatusCode.ServiceUnavailable
                    or HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout))
                {
                    return response;
                }

                response.Dispose();
            }
            catch (HttpRequestException)
            {
                // Чекаємо й пробуємо знову.
            }

            await Task.Delay(pause, time, ct);
        }

        return await base.SendAsync(request, ct);   // остання спроба каже правду
    }

    private static bool IsRepeatable(HttpRequestMessage request) =>
        request.Method == HttpMethod.Get || request.Headers.Contains("Idempotency-Key");
}

/// <summary>Додає токен доступу, а коли той застарів, один раз міняє його на новий.</summary>
public sealed class TokenHandler(ITokenStore store) : DelegatingHandler
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var tokens = await store.LoadAsync();
        Attach(request, tokens);
        var response = await base.SendAsync(request, ct);
        if (response.StatusCode != HttpStatusCode.Unauthorized || tokens is null)
        {
            return response;
        }

        if (await RenewAsync(request, tokens, ct) is not { } fresh)
        {
            return response;
        }

        response.Dispose();
        Attach(request, fresh);
        return await base.SendAsync(request, ct);
    }

    private async Task<TokenPair?> RenewAsync(
        HttpRequestMessage request, TokenPair used, CancellationToken ct)
    {
        await _oneAtATime.WaitAsync(ct);
        try
        {
            // Поки ми чекали, сусідній запит міг уже оновити пару.
            var current = await store.LoadAsync();
            if (current is not null && current.AccessToken != used.AccessToken)
            {
                return current;
            }

            using var renew = new HttpRequestMessage(
                HttpMethod.Post, new Uri(request.RequestUri!, "/api/v1/login/refresh"))
            {
                Content = JsonContent.Create(new { used.RefreshToken }),
            };
            using var response = await base.SendAsync(renew, ct);
            var fresh = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<TokenPair>(ct)
                : null;
            if (fresh is not null || response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await store.SaveAsync(fresh);   // null: увійти доведеться наново
            }

            return fresh;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private static void Attach(HttpRequestMessage request, TokenPair? tokens) =>
        request.Headers.Authorization =
            tokens is null ? null : new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
}
