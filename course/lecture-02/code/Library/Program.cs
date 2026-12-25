using Library;

// dotnet run -- join          один приклад
// dotnet run -- all           усі, крім PostgreSQL
// dotnet run -- save          усі, вивід записується в output/*.txt
// dotnet run -- isolation     потрібен контейнер із PostgreSQL, див. README
Console.OutputEncoding = System.Text.Encoding.UTF8;
var demos = new Dictionary<string, Func<TextWriter, Task>>
{
    ["integrity"] = Plain(Integrity.Run),
    ["injection"] = Plain(Injection.Run),
    ["transaction"] = Plain(Transactions.Run),
    ["index"] = Plain(Indexes.Run),
    ["ef-schema"] = Plain(EfTour.Schema),
    ["ef-tracking"] = Plain(EfTour.Tracking),
    ["ef-query"] = Plain(EfTour.Queries),
    ["ef-nplus1"] = Plain(EfTour.NPlusOne),
    ["isolation"] = Isolation.RunAsync,
};
foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "sql")).Order().Skip(2))
{
    demos[Path.GetFileNameWithoutExtension(file)[3..]] = Plain(output =>
    {
        using var db = new Db();
        db.Print(File.ReadAllText(file), output);
    });
}

var save = args is ["save", ..];
var many = save || args is ["all"];
foreach (var (name, run) in demos.Where(d => many ? d.Key != "isolation" : args.Contains(d.Key)))
{
    using var text = new StringWriter { NewLine = "\n" };
    await run(text);
    Console.WriteLine($"===== {name}\n{text}");
    if (save)
    {
        await File.WriteAllTextAsync(Path.Combine("output", name + ".txt"), text.ToString().TrimEnd() + "\n");
    }
}

static Func<TextWriter, Task> Plain(Action<TextWriter> run) => output =>
{
    run(output);
    return Task.CompletedTask;
};
