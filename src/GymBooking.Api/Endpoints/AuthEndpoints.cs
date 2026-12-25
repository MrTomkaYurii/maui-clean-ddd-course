using GymBooking.Api.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Endpoints;

public sealed record LoginRequest(string Login, string Password);

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api) =>
        api.MapPost("/auth/login", SignIn)
            .AllowAnonymous()
            .WithTags("Вхід")
            .WithSummary("Обміняти логін і пароль на токен");

    private static Results<Ok<AccessToken>, ProblemHttpResult> SignIn(LoginRequest request, TokenIssuer issuer) =>
        issuer.SignIn(request.Login, request.Password) is { } token
            ? TypedResults.Ok(token)
            : TypedResults.Problem(
                detail: "Логін або пароль неправильні.", statusCode: StatusCodes.Status401Unauthorized, title: "Вхід не вдався");
}
