using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Todo.Tests;

public sealed class ServerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("todo-server-").FullName;

    [Fact]
    public async Task Healthy_server_says_which_builds_it_still_understands()
    {
        await using var server = Start(("Todo:Folder", _folder), ("Todo:OldestBuild", "2"));
        var client = server.CreateClient();

        (await client.GetAsync("/health")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetFromJsonAsync<AppPolicy>("/api/v1/app")).ShouldBe(new AppPolicy(Latest: 2, Oldest: 2));
    }

    [Fact]
    public async Task Server_without_a_folder_does_not_start()
    {
        await using var server = Start(("Todo:Folder", null));

        Should.Throw<InvalidOperationException>(() => server.CreateClient())
            .Message.ShouldBe("Не задано Todo:Folder.");
    }

    private static WebApplicationFactory<Program> Start(params (string Key, string? Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Production");
            foreach (var (key, value) in settings)
            {
                web.UseSetting(key, value);
            }
        });

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
