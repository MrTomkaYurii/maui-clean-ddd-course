using System.Text.Json.Serialization;
using GymBooking.Api;
using GymBooking.Api.Auth;
using GymBooking.Api.Endpoints;
using GymBooking.Api.Http;
using GymBooking.Application;
using GymBooking.Infrastructure;
using GymBooking.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Ті самі два рядки, що й у мобільному застосунку: сценарії та адаптери.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Studio") ?? "Data Source=gymbooking-server.db3");

// 2. Те, що стосується лише HTTP.
builder.Services.ConfigureHttpJsonOptions(json =>
    json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ConcurrencyConflictHandler>();
builder.Services.AddOpenApi();
builder.Services.AddStudioAuthentication(builder.Configuration);
builder.Services.AddScoped<DemoData>();
builder.Services.AddHealthChecks().AddCheck<DatabaseCheck>("database");

var app = builder.Build();

// 3. Конвеєр: порядок рядків є порядком ланок.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json — опис для програм
    app.MapScalarApiReference();   // /scalar — та сама сторінка для людей
}

// 4. Маршрути. Здоров'я питає платформа, а вона не має токена.
app.MapHealthChecks("/health");
var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapSchedule();
api.MapSessions();
api.MapMembers();
api.MapStudio();

// 5. База готова раніше, ніж прийде перший запит.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    if (app.Configuration.GetValue<bool>("DemoData"))
    {
        await scope.ServiceProvider.GetRequiredService<DemoData>().SeedIfEmptyAsync();
    }
}

await app.RunAsync();
