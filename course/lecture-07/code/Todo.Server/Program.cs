var builder = WebApplication.CreateBuilder(args);

// Без теки для даних краще не стартувати зовсім, ніж упасти на першому запиті.
if (builder.Configuration["Todo:Folder"] is not { Length: > 0 } folder)
{
    throw new InvalidOperationException("Не задано Todo:Folder.");
}

Directory.CreateDirectory(folder);

builder.Services.AddHealthChecks().AddCheck("folder", new FolderCheck(folder));
var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/api/v1/app", (IConfiguration settings) => new AppPolicy(
    Latest: settings.GetValue("Todo:LatestBuild", 2),
    Oldest: settings.GetValue("Todo:OldestBuild", 1)));

app.Logger.LogInformation("Середовище {Environment}, дані в {Folder}", app.Environment.EnvironmentName, folder);
app.Run();

/// <summary>Яка збірка найновіша і яка найстаріша ще працює із сервером.</summary>
public sealed record AppPolicy(int Latest, int Oldest);

public partial class Program;
