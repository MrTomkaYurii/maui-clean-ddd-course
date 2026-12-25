using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace GymBooking.Api.Auth;

/// <summary>Ролі працівників студії.</summary>
public static class StudioRoles
{
    public const string Admin = "admin";
    public const string Trainer = "trainer";
}

/// <summary>Обліковий запис працівника. Пароля тут немає, лише його геш.</summary>
public sealed class StaffAccount
{
    public required string Login { get; init; }
    public required string DisplayName { get; init; }
    public required string Role { get; init; }
    public required string PasswordHash { get; init; }
}

/// <summary>Розділ «Auth» налаштувань. Ключ підпису в робочому середовищі береться із секретів.</summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";
    public const string Issuer = "gymbooking-api";
    public const string Audience = "gymbooking-app";

    public string SigningKey { get; init; } = string.Empty;
    public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromHours(8);
    public IReadOnlyList<StaffAccount> Accounts { get; init; } = [];

    public SymmetricSecurityKey CreateKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}

public static class StudioAuthRegistration
{
    public static IServiceCollection AddStudioAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.Section))
            .Validate(o => o.SigningKey.Length >= 32, "Auth:SigningKey має містити щонайменше 32 символи.")
            .ValidateOnStart();
        services.AddSingleton<PasswordHasher<StaffAccount>>();
        services.AddSingleton<TokenIssuer>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<Microsoft.Extensions.Options.IOptions<AuthOptions>>((jwt, auth) =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = AuthOptions.Issuer,
                    ValidAudience = AuthOptions.Audience,
                    IssuerSigningKey = auth.Value.CreateKey(),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(StudioRoles.Admin, p => p.RequireRole(StudioRoles.Admin));
        return services;
    }
}
