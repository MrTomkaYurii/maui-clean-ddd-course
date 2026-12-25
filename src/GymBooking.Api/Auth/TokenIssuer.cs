using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GymBooking.Api.Auth;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt, string DisplayName, string Role);

/// <summary>Перевіряє пароль і видає підписаний токен.</summary>
public sealed class TokenIssuer(IOptions<AuthOptions> options, PasswordHasher<StaffAccount> hasher)
{
    public AccessToken? SignIn(string login, string password)
    {
        var auth = options.Value;
        var account = auth.Accounts.FirstOrDefault(
            a => string.Equals(a.Login, login, StringComparison.OrdinalIgnoreCase));
        if (account is null
            || hasher.VerifyHashedPassword(account, account.PasswordHash, password)
                == PasswordVerificationResult.Failed)
        {
            // Та сама відповідь на чужий логін і на хибний пароль.
            return null;
        }

        var expiresAt = DateTimeOffset.UtcNow.Add(auth.TokenLifetime);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = AuthOptions.Issuer,
            Audience = AuthOptions.Audience,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", account.Login),
                new Claim("name", account.DisplayName),
                new Claim("role", account.Role),
            ]),
            SigningCredentials = new SigningCredentials(
                auth.CreateKey(), SecurityAlgorithms.HmacSha256),
        });
        return new AccessToken(token, expiresAt, account.DisplayName, account.Role);
    }
}
