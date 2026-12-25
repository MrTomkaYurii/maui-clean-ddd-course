using System.Net;
using System.Net.Http.Json;
using CommunityToolkit.Mvvm.Messaging;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Client;

/// <summary>Де токен переживає закриття застосунку. У MAUI це SecureStorage.</summary>
public interface ITokenStore
{
    Task<AccessToken?> LoadAsync();

    Task SaveAsync(AccessToken? token);
}

/// <summary>Хто увійшов на цьому пристрої. Один на весь застосунок.</summary>
public sealed class StudioAccount(
    IHttpClientFactory clients, ITokenStore store, TimeProvider time, IMessenger messenger) : IStudioAccount
{
    public const string HttpName = "studio-sign-in";

    private AccessToken? _token;

    public bool NeedsSignIn => Current is null;

    public string? DisplayName => Current?.DisplayName;

    /// <summary>Чинний токен. Прострочений усе одно відхилив би сервер, тож не показуємо і його.</summary>
    public AccessToken? Current => _token is { } token && token.ExpiresAt > time.GetUtcNow() ? token : null;

    public async Task RestoreAsync() => _token = await store.LoadAsync();

    public async Task<Result> SignInAsync(
        string login, string password, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await clients.CreateClient(HttpName).PostAsJsonAsync(
                "auth/login", new { login, password }, StudioApiClient.Json, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new Error("Auth.Wrong", "Логін або пароль неправильні.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return ApiErrors.Server;
            }

            _token = await response.Content.ReadFromJsonAsync<AccessToken>(
                StudioApiClient.Json, cancellationToken);
            await store.SaveAsync(_token);
            return Result.Success();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
                                   && !cancellationToken.IsCancellationRequested)
        {
            return ApiErrors.Offline;
        }
    }

    public Task SignOutAsync()
    {
        _token = null;
        return store.SaveAsync(null);
    }

    /// <summary>Сервер відповів 401: повідомляємо всіх, кому це важливо, не знаючи, хто вони.</summary>
    internal async Task ExpireAsync()
    {
        if (_token is null)
        {
            return;   // десять запитів отримали 401 разом, а сказати треба один раз
        }

        await SignOutAsync();
        messenger.Send(new SignedOutMessage(ApiErrors.SignedOut.Message));
    }
}
