using System.Text.Json;
using GymBooking.Client;

namespace GymBooking.Maui.Services;

/// <summary>
/// Токен у сховищі системи: на Android його шифрує ключ із Keystore, на iOS це Keychain.
/// Звичайні Preferences лежать відкритим файлом, тому для токена не годяться (лекція 6, розділ 6.11).
/// </summary>
internal sealed class SecureTokenStore : ITokenStore
{
    private const string Key = "studio-token";

    public async Task<AccessToken?> LoadAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(Key);
            return json is null ? null : JsonSerializer.Deserialize<AccessToken>(json);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Дані відновлено з резервної копії, а ключ лишився на старому телефоні. Розшифрувати
            // вже не вийде ніколи, тож прибираємо запис і просимо увійти ще раз.
            SecureStorage.Default.Remove(Key);
            return null;
        }
    }

    public Task SaveAsync(AccessToken? token)
    {
        if (token is not null)
        {
            return SecureStorage.Default.SetAsync(Key, JsonSerializer.Serialize(token));
        }

        SecureStorage.Default.Remove(Key);
        return Task.CompletedTask;
    }
}
