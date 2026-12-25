using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Forecast.Server;

/// <summary>Видає пару токенів. Для навчання вони лежать у пам'яті й нічого в собі не несуть.</summary>
public sealed class Sessions(TimeProvider time, IConfiguration configuration)
{
    public static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, (string Name, DateTimeOffset Until)> _access = new();
    private readonly ConcurrentDictionary<string, string> _refresh = new();

    public Tokens? Open(Login login) =>
        login.Name.Length > 0 && login.Password == configuration["DemoPassword"]
            ? Issue(login.Name)
            : null;

    /// <summary>Токен оновлення одноразовий: викрадений і вже використаний нічого не дасть.</summary>
    public Tokens? Renew(string refreshToken) =>
        _refresh.TryRemove(refreshToken, out var name) ? Issue(name) : null;

    public string? WhoIs(string? authorization) =>
        authorization?.Split(' ') is ["Bearer", var token]
        && _access.TryGetValue(token, out var session) && session.Until > time.GetUtcNow()
            ? session.Name
            : null;

    private Tokens Issue(string name)
    {
        var tokens = new Tokens(Random(), Random(), time.GetUtcNow() + AccessLifetime);
        _access[tokens.AccessToken] = (name, tokens.ExpiresAt);
        _refresh[tokens.RefreshToken] = name;
        return tokens;
    }

    private static string Random() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
}
