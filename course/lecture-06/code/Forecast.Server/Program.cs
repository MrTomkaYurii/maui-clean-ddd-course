using Forecast.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<Station>();
builder.Services.AddSingleton<Sessions>();
var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

var api = app.MapGroup("/api/v1");

api.MapPost("/login", (Login login, Sessions sessions) =>
    sessions.Open(login) is { } tokens ? Results.Ok(tokens) : Results.Unauthorized());

api.MapPost("/login/refresh", (Refresh refresh, Sessions sessions) =>
    sessions.Renew(refresh.RefreshToken) is { } tokens ? Results.Ok(tokens) : Results.Unauthorized());

api.MapGet("/forecast/{city}", (string city, Station station) =>
    station.Forecast(city) is { } day
        ? Results.Ok(new ForecastV1(day.City, day.Celsius, day.Sky, day.MeasuredAt))
        : Results.Problem(
            statusCode: 404, title: "Не знайдено", detail: $"Міста «{city}» немає в нашому списку.",
            extensions: new Dictionary<string, object?> { ["code"] = "City.Unknown" }));

api.MapPost("/reports", (ReportV1 report, HttpRequest request, Station station, Sessions sessions) =>
{
    if (sessions.WhoIs(request.Headers.Authorization) is not { } author)
    {
        return Results.Unauthorized();
    }

    if (report.Celsius is < -60 or > 60)
    {
        return Results.Problem(
            statusCode: 400, title: "Форму заповнено неправильно",
            detail: "Температура має бути від −60 до 60 градусів.",
            extensions: new Dictionary<string, object?> { ["code"] = "Report.Celsius" });
    }

    var key = request.Headers["Idempotency-Key"].ToString();
    return Results.Ok(new ReportAccepted(station.Accept(key, report, author)));
});

app.Run();

public partial class Program;
