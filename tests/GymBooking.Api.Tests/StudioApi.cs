using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using GymBooking.Api.Auth;
using GymBooking.Api.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace GymBooking.Api.Tests;

/// <summary>Увесь сервер у пам'яті тесту. База SQLite теж у пам'яті і зникає разом із ним.</summary>
public sealed class StudioApi : WebApplicationFactory<Program>
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly SqliteConnection _keepAlive;
    private readonly string _connectionString =
        $"Data Source=api-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    public StudioApi()
    {
        // База в пам'яті живе, доки відкрите хоч одне з'єднання.
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Studio", _connectionString);
        builder.UseSetting("DemoData", "false");
    }

    public Task<HttpClient> AdminAsync() => SignInAsync("marina", "admin-demo-2027");

    public Task<HttpClient> TrainerAsync() => SignInAsync("koval", "trainer-demo-2027");

    private async Task<HttpClient> SignInAsync(string login, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(login, password));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = await response.Content.ReadFromJsonAsync<AccessToken>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.Token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _keepAlive.Dispose();
    }
}
