using Microsoft.Extensions.Logging;
using Todo.Core;

namespace Todo.Tests;

public sealed class FolderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("todo-").FullName;

    private string Path => System.IO.Path.Combine(_folder, "todo.json");

    [Fact]
    public void Replacing_keeps_the_previous_file_nearby()
    {
        SafeFile.Replace(Path, "перший");
        SafeFile.Replace(Path, "другий");

        File.ReadAllText(Path).ShouldBe("другий");
        File.ReadAllText(Path + ".bak").ShouldBe("перший");
    }

    [Fact]
    public void Erase_forgets_the_backup_too()
    {
        SafeFile.Replace(Path, "[1]");
        SafeFile.Replace(Path, "[2]");
        var data = new PersonalData(_folder);

        data.Erase();

        Directory.EnumerateFiles(_folder).ShouldBeEmpty();
        data.Export().ShouldBe("[]");
    }

    [Fact]
    public void Journal_has_no_place_for_the_text_of_an_item()
    {
        var log = new Lines();

        Journal.SaveFailed(log, new IOException("Диск повний"), id: 7);

        log.Written.ShouldHaveSingleItem().ShouldBe("20 Error: Не вдалося зберегти справу 7");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Lines : ILogger
    {
        public List<string> Written { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => true;

        public void Log<TState>(
            LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> format) =>
            Written.Add($"{id.Id} {level}: {format(state, ex)}");
    }
}
