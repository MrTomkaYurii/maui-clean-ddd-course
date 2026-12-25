using System.Net.Http.Json;
using Forecast.Core;
using Forecast.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Forecast.Tests;

/// <summary>Справжній сервер у пам'яті, справжній клієнт і «кабель», який можна висмикнути.</summary>
public sealed class Rig : IDisposable
{
    public Rig() => Server = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(Clock)));

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public WebApplicationFactory<Program> Server { get; }

    public Station Station => Server.Services.GetRequiredService<Station>();

    public Tokens Tokens { get; } = new();

    public List<string> Sent { get; } = [];

    /// <summary>Що зламати: отримує номер спроби (від 1) і справжню дію.</summary>
    public Func<int, Func<Task<HttpResponseMessage>>, Task<HttpResponseMessage>> Line { get; set; } =
        (_, send) => send();

    public ForecastClient Client()
    {
        var cable = new Cable(this) { InnerHandler = Server.Server.CreateHandler() };
        var tokens = new TokenHandler(Tokens) { InnerHandler = cable };
        return new(new HttpClient(new RetryHandler(Clock) { InnerHandler = tokens })
        {
            BaseAddress = new Uri("http://localhost/api/v1/"),
        });
    }

    public async Task SignInAsync()
    {
        var response = await Server.CreateClient().PostAsJsonAsync(
            "/api/v1/login", new { name = "olena", password = "weather" });
        await Tokens.SaveAsync(await response.Content.ReadFromJsonAsync<TokenPair>());
    }

    /// <summary>Паузи між спробами минають за годинником тесту.</summary>
    public async Task<T> SkipPausesAsync<T>(Task<T> task)
    {
        for (var i = 0; i < 200 && !task.IsCompleted; i++)
        {
            Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(5);
        }

        return await task;
    }

    public void Dispose() => Server.Dispose();

    private sealed class Cable(Rig rig) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            rig.Sent.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            return rig.Line(rig.Sent.Count, () => base.SendAsync(request, ct));
        }
    }
}

public sealed class Tokens : ITokenStore
{
    public TokenPair? Saved { get; private set; }

    public Task<TokenPair?> LoadAsync() => Task.FromResult(Saved);

    public Task SaveAsync(TokenPair? tokens)
    {
        Saved = tokens;
        return Task.CompletedTask;
    }
}
