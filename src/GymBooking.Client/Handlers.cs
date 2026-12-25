using System.Net;
using System.Net.Http.Headers;

namespace GymBooking.Client;

/// <summary>Додає токен до кожного запиту й помічає, коли сервер його більше не приймає.</summary>
public sealed class BearerHandler(StudioAccount account) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (account.Current is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await account.ExpireAsync();
        }

        return response;
    }
}

/// <summary>
/// Повторює лише читання: двічі прочитаний розклад нікому не шкодить, а двічі записаний клієнт шкодить.
/// </summary>
public sealed class RetryReadsHandler(TimeProvider time) : DelegatingHandler
{
    private static readonly TimeSpan[] Pauses =
        [TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1.5)];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        foreach (var pause in request.Method == HttpMethod.Get ? Pauses : [])
        {
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                if (!IsTemporary(response.StatusCode))
                {
                    return response;
                }

                response.Dispose();
            }
            catch (HttpRequestException)
            {
                // Мережа щойно зникла: дамо їй коротку паузу.
            }

            await Task.Delay(pause, time, cancellationToken);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private static bool IsTemporary(HttpStatusCode status) =>
        status is HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;
}
